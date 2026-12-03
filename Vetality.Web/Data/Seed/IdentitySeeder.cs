using Microsoft.AspNetCore.Identity;
using Vetality.Web.Authorization;
using Vetality.Web.Models.Entities;

namespace Vetality.Web.Data.Seed;

// Creates the three roles and the admin account (S6, S7) at every application start,
// in every environment (D47). Idempotent: existing records are not created again.
// Failures throw (fail-fast): the app must not start with a missing role or admin.
// (Exceptions are fine here — this is startup code, not a service called by users.)
public static class IdentitySeeder
{
    // Required by the assignment PDF (S7); public information, not a secret (D48).
    private const string AdminEmail = "b241200044@sakarya.edu.tr";
    private const string AdminPassword = "sau";

    public static async Task SeedAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        await SeedRolesAsync(roleManager);
        await SeedAdminAsync(userManager);
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var roleName in Roles.All)
        {
            if (await roleManager.RoleExistsAsync(roleName))
                continue;

            var result = await roleManager.CreateAsync(new IdentityRole(roleName));
            EnsureSucceeded(result, $"'{roleName}' rolü oluşturulamadı");
        }
    }

    private static async Task SeedAdminAsync(UserManager<ApplicationUser> userManager)
    {
        var admin = await userManager.FindByEmailAsync(AdminEmail);

        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = AdminEmail,        // user name = e-mail (D46)
                Email = AdminEmail,
                EmailConfirmed = true,        // D31
                FirstName = "Vetality",
                LastName = "Admin",
                CreatedAt = DateTime.UtcNow   // Kind=Utc → timestamptz (D29, D42)
            };

            // D11 / D31: "sau" would be rejected by the password rules (D45), so the hash is
            // produced directly with PasswordHasher and CreateAsync is called WITHOUT a password.
            // CreateAsync(user) runs only the user validators (e-mail, user name), not the password ones.
            // Login later verifies "sau" against this hash in the normal way.
            admin.PasswordHash = new PasswordHasher<ApplicationUser>().HashPassword(admin, AdminPassword);

            var createResult = await userManager.CreateAsync(admin);
            EnsureSucceeded(createResult, "Admin kullanıcısı oluşturulamadı");
        }
        // If the admin already exists its password is NOT touched (it may have been changed).

        // Runs in both cases: repairs an admin that exists but lost its role.
        if (!await userManager.IsInRoleAsync(admin, Roles.Admin))
        {
            var roleResult = await userManager.AddToRoleAsync(admin, Roles.Admin);
            EnsureSucceeded(roleResult, "Admin kullanıcısı Admin rolüne eklenemedi");
        }
    }

    // Identity reports errors as a result object, not as exceptions; turn a failure into
    // an exception that lists every error so the startup log says exactly what went wrong.
    private static void EnsureSucceeded(IdentityResult result, string message)
    {
        if (result.Succeeded)
            return;

        var errors = string.Join("; ", result.Errors.Select(e => $"{e.Code}: {e.Description}"));
        throw new InvalidOperationException($"Seed hatası – {message}: {errors}");
    }
}
