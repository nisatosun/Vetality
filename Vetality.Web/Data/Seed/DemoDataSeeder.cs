using Microsoft.AspNetCore.Identity;
using Vetality.Web.Models.Entities;
using Vetality.Web.Services;

namespace Vetality.Web.Data.Seed;

// Demo data for presentation and screenshots — Development only (D28).
// Grows session by session: 03 members · 04 services/vets · 05 pets/vaccinations · 06 appointments.
// Two separate owners are needed later for the "change the id in the URL" test (S8).
// Idempotent (existing accounts are skipped) and fail-fast (a failure stops the app).
public static class DemoDataSeeder
{
    // Fake accounts for the local database only; listed in the README, not secrets (D48).
    // The password satisfies the normal member rules (D45).
    private const string DemoPassword = "Demo.1234";

    private static readonly (string FirstName, string LastName, string Email)[] DemoMembers =
    [
        ("Ayşe", "Yılmaz", "ayse.yilmaz@example.com"),
        ("Mehmet", "Kaya", "mehmet.kaya@example.com")
    ];

    public static async Task SeedAsync(IServiceProvider services)
    {
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var accountService = services.GetRequiredService<IAccountService>();

        foreach (var (firstName, lastName, email) in DemoMembers)
        {
            if (await userManager.FindByEmailAsync(email) is not null)
                continue;

            // Same path as the Register page (D4): user + Uye role in one transaction.
            var result = await accountService.RegisterMemberAsync(firstName, lastName, email, DemoPassword);
            if (!result.Succeeded)
                throw new InvalidOperationException(
                    $"Seed hatası – demo üye '{email}' oluşturulamadı: {string.Join("; ", result.Errors)}");
        }
    }
}
