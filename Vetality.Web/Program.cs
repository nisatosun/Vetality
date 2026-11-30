using Microsoft.EntityFrameworkCore;
using Vetality.Web.Data;

var builder = WebApplication.CreateBuilder(args);

// Connection string comes from User Secrets in Development (never from appsettings.json — D12).
// Fail fast: stop at startup with a clear message instead of failing later on the first query.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "'DefaultConnection' bağlantı dizesi bulunamadı. " +
        "Ayarlamak için: dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"...\" --project Vetality.Web");

// EF Core with PostgreSQL (Npgsql). One AppDbContext instance per HTTP request (scoped).
builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

// Add services to the container.
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
