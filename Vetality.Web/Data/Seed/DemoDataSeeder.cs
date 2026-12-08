using Microsoft.AspNetCore.Identity;
using Vetality.Web.Models.Entities;
using Vetality.Web.Models.Enums;
using Vetality.Web.Services;

namespace Vetality.Web.Data.Seed;

// Demo data for presentation and screenshots — Development only (D28).
// Grows session by session: 03 members · 04 services/vets · 05 pets/vaccinations · 06 appointments.
// Two separate owners are needed later for the "change the id in the URL" test (S8).
// Idempotent and fail-fast (a failure stops the app). Members: existing accounts are skipped.
// Services, veterinarians and pets: only into an empty list, so deleted ones do not come back (D62).
// Pets have no photos: image files are not in the repository (App_Data/uploads is git-ignored, D64).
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

    // Examples from the assignment (F2); different durations are useful for the overlap check (F12).
    private static readonly (string Name, int DurationMinutes, decimal Price)[] DemoServices =
    [
        ("Muayene", 30, 750),
        ("Aşı", 15, 500),
        ("Kısırlaştırma", 120, 4500),
        ("Diş Temizliği", 60, 2000),
        ("Tıraş ve Bakım", 45, 900)
    ];

    private record DemoVeterinarian(
        string FirstName, string LastName, string Email, string Title,
        string[] Specialties, string[] Services,
        (DayOfWeek Day, int StartHour, int EndHour)[] Availability);

    private static readonly DemoVeterinarian[] DemoVeterinarians =
    [
        new("Zeynep", "Demir", "zeynep.demir@example.com", "Veteriner Hekim",
            ["Küçük Hayvan", "Dermatoloji"],
            ["Muayene", "Aşı", "Tıraş ve Bakım"],
            [
                (DayOfWeek.Monday, 9, 12), (DayOfWeek.Monday, 13, 17),
                (DayOfWeek.Tuesday, 9, 12), (DayOfWeek.Tuesday, 13, 17),
                (DayOfWeek.Wednesday, 9, 12), (DayOfWeek.Wednesday, 13, 17),
                (DayOfWeek.Thursday, 9, 12), (DayOfWeek.Thursday, 13, 17),
                (DayOfWeek.Friday, 9, 12), (DayOfWeek.Friday, 13, 17)
            ]),
        new("Can", "Arslan", "can.arslan@example.com", "Uzman Veteriner Hekim",
            ["Küçük Hayvan", "Cerrahi"],
            ["Muayene", "Kısırlaştırma", "Diş Temizliği"],
            [(DayOfWeek.Monday, 10, 18), (DayOfWeek.Wednesday, 10, 18), (DayOfWeek.Friday, 10, 18)]),
        new("Deniz", "Şahin", "deniz.sahin@example.com", "Veteriner Hekim",
            ["Egzotik Hayvan"],
            ["Muayene", "Aşı"],
            [(DayOfWeek.Tuesday, 9, 18), (DayOfWeek.Thursday, 9, 18), (DayOfWeek.Saturday, 9, 13)])
    ];

    // Vaccination dates are relative to ClinicClock.Today, so the demo stays meaningful on any day
    // (upcoming, overdue and finished doses). Negative NextDoseInDays = a dose date in the past (overdue).
    private record DemoVaccination(string Name, int DaysAgo, int? NextDoseInDays, string? VeterinarianEmail);

    private record DemoPet(
        string OwnerEmail, string Name, Species Species, string Breed,
        DateOnly BirthDate, decimal WeightKg, DemoVaccination[] Vaccinations);

    // "Pamuk" on purpose: the assignment's MCP example ("Pamuk'un bir sonraki aşısı ne zaman?", Session 08).
    private static readonly DemoPet[] DemoPets =
    [
        new("ayse.yilmaz@example.com", "Pamuk", Species.Cat, "Tekir", new DateOnly(2021, 4, 12), 4.35m,
        [
            new("Karma (FVRCP)", 351, 14, "zeynep.demir@example.com"),   // upcoming dose
            new("Kuduz", 400, -35, null)                                   // overdue, given at another clinic
        ]),
        new("ayse.yilmaz@example.com", "Karabaş", Species.Dog, "Kangal", new DateOnly(2019, 9, 3), 38.5m,
        [
            new("Karma (DHPP)", 345, 21, "zeynep.demir@example.com"),
            new("Kuduz", 120, 245, "zeynep.demir@example.com"),
            new("İç parazit", 60, null, "zeynep.demir@example.com")       // no further dose
        ]),
        new("mehmet.kaya@example.com", "Boncuk", Species.Bird, "Muhabbet kuşu", new DateOnly(2023, 5, 20), 0.04m,
        [
            new("Polyomavirüs", 90, 275, "deniz.sahin@example.com")
        ]),
        new("mehmet.kaya@example.com", "Fındık", Species.Rodent, "Hamster", new DateOnly(2024, 2, 10), 0.15m, [])
    ];

    public static async Task SeedAsync(IServiceProvider services)
    {
        await SeedMembersAsync(services);
        await SeedServicesAsync(services);
        await SeedVeterinariansAsync(services);   // needs the services and specialties
        await SeedPetsAsync(services);            // last: needs the members and veterinarians
    }

    private static async Task SeedMembersAsync(IServiceProvider services)
    {
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var accountService = services.GetRequiredService<IAccountService>();

        foreach (var (firstName, lastName, email) in DemoMembers)
        {
            if (await userManager.FindByEmailAsync(email) is not null)
                continue;

            // Same path as the Register page (D4): user + Uye role in one transaction.
            var result = await accountService.RegisterMemberAsync(firstName, lastName, email, DemoPassword);
            EnsureSucceeded(result, email);
        }
    }

    private static async Task SeedServicesAsync(IServiceProvider services)
    {
        var catalog = services.GetRequiredService<IServiceCatalogService>();
        if ((await catalog.GetAllAsync()).Count > 0)
            return;

        foreach (var (name, durationMinutes, price) in DemoServices)
        {
            var result = await catalog.CreateAsync(
                new Service { Name = name, DurationMinutes = durationMinutes, Price = price });
            EnsureSucceeded(result, name);
        }
    }

    private static async Task SeedVeterinariansAsync(IServiceProvider services)
    {
        var veterinarianService = services.GetRequiredService<IVeterinarianService>();
        if ((await veterinarianService.GetAllAsync()).Count > 0)
            return;

        var specialties = await services.GetRequiredService<ISpecialtyService>().GetAllAsync();
        var clinicServices = await services.GetRequiredService<IServiceCatalogService>().GetAllAsync();

        foreach (var demo in DemoVeterinarians)
        {
            // Ids are found by name; one that the admin renamed or deleted is simply not assigned.
            var veterinarian = new Veterinarian
            {
                User = new ApplicationUser { FirstName = demo.FirstName, LastName = demo.LastName, Email = demo.Email },
                Title = demo.Title,
                Specialties = specialties.Where(s => demo.Specialties.Contains(s.Name))
                    .Select(s => new VeterinarianSpecialty { SpecialtyId = s.Id }).ToList(),
                ServiceOfferings = clinicServices.Where(s => demo.Services.Contains(s.Name))
                    .Select(s => new VeterinarianServiceOffering { ServiceId = s.Id }).ToList()
            };
            EnsureSucceeded(await veterinarianService.CreateAsync(veterinarian, DemoPassword), demo.Email);

            // CreateAsync does not return the new Id.
            var id = (await veterinarianService.GetAllAsync()).Single(v => v.User.Email == demo.Email).Id;
            foreach (var (day, startHour, endHour) in demo.Availability)
            {
                var result = await veterinarianService.AddAvailabilityAsync(new VeterinarianAvailability
                {
                    VeterinarianId = id,
                    DayOfWeek = day,
                    StartTime = new TimeOnly(startHour, 0),
                    EndTime = new TimeOnly(endHour, 0)
                });
                EnsureSucceeded(result, $"{demo.Email} müsaitlik");
            }
        }
    }

    private static async Task SeedPetsAsync(IServiceProvider services)
    {
        var petService = services.GetRequiredService<IPetService>();
        if ((await petService.GetAllForAdminAsync()).Count > 0)   // only if there are no pets at all (D62)
            return;

        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var vaccinationService = services.GetRequiredService<IVaccinationService>();

        // Active veterinarians only: an inactive one would be refused by the service (D65) and, the seed
        // being fail-fast, the app would not start. Missing or inactive → the vaccination has no veterinarian.
        var activeVeterinarianIds = (await services.GetRequiredService<IVeterinarianService>().GetAllAsync())
            .Where(v => v.IsActive && v.User.Email is not null)
            .ToDictionary(v => v.User.Email!, v => v.Id);
        var today = ClinicClock.Today;

        foreach (var demo in DemoPets)
        {
            // A demo member that does not exist (e.g. deleted) simply has no demo pets.
            var owner = await userManager.FindByEmailAsync(demo.OwnerEmail);
            if (owner is null)
                continue;

            // Same path as the member's "Yeni Hayvan" form (D4).
            var petResult = await petService.CreateAsync(owner.Id, new Pet
            {
                Name = demo.Name,
                Species = demo.Species,
                Breed = demo.Breed,
                BirthDate = demo.BirthDate,
                WeightKg = demo.WeightKg
            });
            EnsureSucceeded(petResult, demo.Name);

            foreach (var vaccination in demo.Vaccinations)
            {
                var administered = today.AddDays(-vaccination.DaysAgo);
                var result = await vaccinationService.CreateAsync(petResult.Value, new Vaccination
                {
                    VaccineName = vaccination.Name,
                    AdministeredDate = administered,
                    NextDoseDate = vaccination.NextDoseInDays is { } days ? today.AddDays(days) : null,
                    VeterinarianId = vaccination.VeterinarianEmail is { } email
                        && activeVeterinarianIds.TryGetValue(email, out var id) ? id : null
                });
                EnsureSucceeded(result, $"{demo.Name} – {vaccination.Name}");
            }
        }
    }

    private static void EnsureSucceeded(ServiceResult result, string record)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(
                $"Seed hatası – demo kaydı '{record}' oluşturulamadı: {string.Join("; ", result.Errors)}");
    }
}
