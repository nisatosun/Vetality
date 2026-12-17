using Microsoft.AspNetCore.Authentication;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using Vetality.Web.Authorization;
using Vetality.Web.Data;
using Vetality.Web.Data.Seed;
using Vetality.Web.Mcp;
using Vetality.Web.Models.Entities;
using Vetality.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Connection string comes from User Secrets in Development (never from appsettings.json — D12).
// Fail fast: stop at startup with a clear message instead of failing later on the first query.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "'DefaultConnection' bağlantı dizesi bulunamadı. " +
        "Ayarlamak için: dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"...\" --project Vetality.Web");

// EF Core with PostgreSQL (Npgsql). One AppDbContext instance per HTTP request (scoped).
builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

// ASP.NET Core Identity (S6): UserManager, SignInManager, RoleManager + cookie authentication.
// Users and roles are stored in AppDbContext (AspNetUsers, AspNetRoles ... — D36).
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        // Password (D45): Identity defaults, only the minimum length raised from 6 to 8.
        // The admin's "sau" password (S7) bypasses these rules via PasswordHasher in the seed (D11, D31).
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;

        // User name = e-mail (D46): one account per address.
        options.User.RequireUniqueEmail = true;

        // No e-mail sending in the project, so account confirmation is off (D46).
        options.SignIn.RequireConfirmedAccount = false;
        options.SignIn.RequireConfirmedEmail = false;

        // Lockout against password guessing: 5 wrong attempts → account locked for 5 minutes.
        // Applies to every new user (including seeded ones); the counter resets on a successful login.
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddErrorDescriber<TurkishIdentityErrorDescriber>();

// Authentication cookie created by Identity: where to send the user when needed.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";              // not signed in → login page (with ReturnUrl)
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied"; // signed in but wrong role
});

// Second authentication scheme for the MCP endpoint (F20, D8): Bearer token → user.
// AddAuthentication() without arguments keeps Identity's cookie as the default scheme.
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpTokenAuthenticationHandler>(
        McpTokenAuthenticationHandler.SchemeName, configureOptions: null);

// Business services (Services/): one instance per HTTP request, like AppDbContext they use.
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<IMcpTokenService, McpTokenService>();
builder.Services.AddScoped<IClinicService, ClinicService>();
builder.Services.AddScoped<ISpecialtyService, SpecialtyService>();
builder.Services.AddScoped<IServiceCatalogService, ServiceCatalogService>();
builder.Services.AddScoped<IVeterinarianService, VeterinarianService>();
builder.Services.AddScoped<PhotoStorage>();
builder.Services.AddScoped<IPetService, PetService>();
builder.Services.AddScoped<IVaccinationService, VaccinationService>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();

// MCP server (F18) over HTTP. IHttpContextAccessor: lets MCP tools read the signed-in user.
builder.Services.AddHttpContextAccessor();
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithTools<VetalityTools>();

// MVC. Model binding runs BEFORE our validation attributes: if the posted text cannot be converted
// (e.g. "abc" → decimal), the message comes from here, so the defaults are replaced with Turkish ones (S3).
builder.Services.AddControllersWithViews(options =>
{
    var messages = options.ModelBindingMessageProvider;
    messages.SetValueMustBeANumberAccessor(field => $"{field} sayı olmalıdır.");   // browser side (data-val-number)
    messages.SetAttemptedValueIsInvalidAccessor((value, field) => $"{field} için '{value}' geçerli bir değer değil.");
    messages.SetValueIsInvalidAccessor(value => $"'{value}' geçerli bir değer değil.");   // e.g. day = 7
    messages.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"'{value}' geçerli bir değer değil.");   // API query, e.g. specialtyId=abc
    messages.SetValueMustNotBeNullAccessor(_ => "Bu alan zorunludur.");            // number/time left empty
    messages.SetMissingRequestBodyRequiredValueAccessor(() => "İstek gövdesi boş olamaz.");   // API: empty JSON body (D91)
})
.AddJsonOptions(options =>
{
    // REST API (D90): enums as text ("Pending"); a number is still accepted, so 99 reaches the service ("Geçersiz durum.").
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    // D91: System.Text.Json's English error text (with C# type names) never goes into the response.
    options.AllowInputFormatterExceptionMessages = false;
})
.ConfigureApiBehaviorOptions(options =>
{
    // [ApiController]'s automatic 400 (D91): Turkish title and messages.
    options.InvalidModelStateResponseFactory = context =>
    {
        var modelState = context.ModelState;
        // An error with an exception and no message = the JSON body could not be read (wrong type, bad JSON).
        var bodyUnreadable = modelState.Any(e => e.Value!.Errors.Any(x => x.Exception is not null && string.IsNullOrEmpty(x.ErrorMessage))
                                                 || e.Key == string.Empty);
        var errors = new ModelStateDictionary();
        foreach (var (key, entry) in modelState)
        {
            // Body unreadable: the extra "body field is required" line on the parameter itself is dropped.
            if (bodyUnreadable && entry.Errors.All(x => x.Exception is null) && key != string.Empty
                && context.ActionDescriptor.Parameters.Any(p => p.Name == key))
                continue;
            foreach (var error in entry.Errors)
                errors.AddModelError(key, string.IsNullOrEmpty(error.ErrorMessage)
                    ? $"Gövde geçerli bir JSON değil ya da '{key}' alanının türü/biçimi hatalı."   // key = JSON path, e.g. $.petId
                    : error.ErrorMessage);
        }
        // The framework's factory: same "type" and "traceId" fields as ApiControllerBase.ProblemFor.
        var problem = context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>()
            .CreateValidationProblemDetails(context.HttpContext, errors, StatusCodes.Status400BadRequest,
                title: "Bir veya daha fazla doğrulama hatası oluştu.");
        return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
    };
});

var app = builder.Build();

// Startup database work (D47). Runs once, before the app starts serving requests.
// AppDbContext, UserManager and RoleManager are "scoped" services (one per HTTP request);
// outside a request there is no scope, so we create one and dispose it when done.
using (var scope = app.Services.CreateScope())
{
    // Development only: apply pending migrations so a fresh clone works with just "dotnet run".
    // In Production migrations are applied manually: dotnet ef database update.
    if (app.Environment.IsDevelopment())
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
    }

    // Every environment: roles + admin account (idempotent, fail-fast).
    await IdentitySeeder.SeedAsync(scope.ServiceProvider);

    // Every environment: initial specialties, only if the table is empty (D55).
    await SpecialtySeeder.SeedAsync(scope.ServiceProvider);

    // Development only: demo accounts (D28, D48). Runs after IdentitySeeder because it needs the Uye role.
    if (app.Environment.IsDevelopment())
    {
        await DemoDataSeeder.SeedAsync(scope.ServiceProvider);
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

// Every request uses Turkish formats (₺1.250,50), whatever the server's or browser's language is (D54).
app.UseRequestLocalization("tr-TR");

// Turkish page for error responses without a body (400, 404, 405 ... — D115). The pipeline below runs again for
// /Home/Status/{code}, so this must come before UseRouting; the status code does not change (D14).
// Not for /api and /mcp: their clients expect the bare status code or ProblemDetails, not HTML (D87, D89, D107).
app.UseWhen(
    context => !context.Request.Path.StartsWithSegments("/api")
            && !context.Request.Path.StartsWithSegments("/mcp"),
    branch => branch.UseStatusCodePagesWithReExecute("/Home/Status/{0}"));

app.UseRouting();

// Order matters: first find out WHO the user is (read the cookie),
// then decide WHETHER they may access the endpoint ([Authorize]).
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// Veterinarian panel (S6): no separate dashboard (D108), so /Vet opens the appointment list.
// Mapped before the general area route, whose default controller (Dashboard) exists only in Admin.
app.MapAreaControllerRoute(
    name: "vet",
    areaName: "Vet",
    pattern: "Vet/{controller=Appointments}/{action=Index}/{id?}")
    .WithStaticAssets();

// Area route (S4): /Admin/Dashboard/Index → Areas/Admin/Controllers/DashboardController.
// {area:exists} matches only area names that really exist. Mapped BEFORE the default route
// so that the link generator also prefers /Admin/... URLs for area links.
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// MCP endpoint (F18, F20). Inline policy (not a named one, D49):
// authenticate ONLY with the token scheme (so failures give 401, not a login redirect)
// and allow only members (ARCHITECTURE §3: MCP is for Uye).
app.MapMcp("/mcp")
    .RequireAuthorization(policy => policy
        .AddAuthenticationSchemes(McpTokenAuthenticationHandler.SchemeName)
        .RequireRole(Roles.Uye));


app.Run();
