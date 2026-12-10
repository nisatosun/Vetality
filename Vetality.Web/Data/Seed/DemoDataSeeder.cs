using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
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

    // ---------- Appointments (Session 06, D79) ----------
    // Day: n-th working day of the veterinarian AFTER today (n > 0) or BEFORE today (n < 0); today is never used,
    // so "start > now" holds at any hour. Times fit the veterinarian's windows on every one of their days:
    // Zeynep weekdays 9–12 / 13–17 · Can Mon/Wed/Fri 10–18 · Deniz Tue/Thu 9–18, Sat 9–13.
    private record DemoNote(string Diagnosis, string? Treatment, string? Notes);

    private record DemoAppointment(
        string OwnerEmail, string PetName, string VeterinarianEmail, string ServiceName,
        int Day, int Hour, int Minute, AppointmentStatus Status,
        string? OwnerNote = null, string? RejectionReason = null, DemoNote? Note = null);

    private const string Ayse = "ayse.yilmaz@example.com", Mehmet = "mehmet.kaya@example.com";
    private const string Zeynep = "zeynep.demir@example.com", Can = "can.arslan@example.com", Deniz = "deniz.sahin@example.com";

    // Every status; two members; three veterinarians. D27 for the presentation: Zeynep sees Pamuk, but not
    // Karabaş (only Rejected + Cancelled with her). Completed in three services for the revenue report (D25).
    private static readonly DemoAppointment[] DemoAppointments =
    [
        // Future: through AppointmentService, as a member would book (D4).
        new(Ayse, "Pamuk", Zeynep, "Muayene", 1, 10, 0, AppointmentStatus.Pending, OwnerNote: "Son günlerde iştahı az."),
        new(Ayse, "Pamuk", Zeynep, "Tıraş ve Bakım", 2, 14, 0, AppointmentStatus.Approved),
        new(Ayse, "Karabaş", Zeynep, "Muayene", 1, 14, 0, AppointmentStatus.Rejected,
            RejectionReason: "Bu saat acil vakalar için ayrıldı, lütfen başka bir saat seçin."),
        new(Ayse, "Karabaş", Zeynep, "Aşı", 3, 9, 0, AppointmentStatus.Cancelled),
        new(Mehmet, "Boncuk", Deniz, "Muayene", 1, 10, 0, AppointmentStatus.Approved),
        new(Mehmet, "Fındık", Deniz, "Muayene", 2, 11, 0, AppointmentStatus.Pending),
        new(Ayse, "Karabaş", Can, "Kısırlaştırma", 1, 10, 0, AppointmentStatus.Pending),

        // Past, Completed: written directly (the service refuses past times), following its rules (D79).
        new(Ayse, "Pamuk", Zeynep, "Muayene", -3, 10, 0, AppointmentStatus.Completed,
            Note: new("Dış kulak iltihabı (otitis externa)", "Kulak damlası, günde 2 kez, 7 gün", "Bir hafta sonra kontrol önerildi.")),
        new(Ayse, "Karabaş", Can, "Diş Temizliği", -2, 14, 0, AppointmentStatus.Completed,
            Note: new("Orta düzey diş taşı", "Ultrasonik diş temizliği yapıldı", null)),
        new(Mehmet, "Boncuk", Deniz, "Aşı", -1, 10, 0, AppointmentStatus.Completed,
            Note: new("Rutin aşı kontrolü, genel durum iyi", "Aşı uygulandı", null)),
        new(Mehmet, "Fındık", Deniz, "Muayene", -2, 11, 0, AppointmentStatus.Completed,
            Note: new("Tırnak uzaması", "Tırnaklar kesildi", "Kafes zemini için öneri verildi.")),
        new(Ayse, "Pamuk", Zeynep, "Aşı", -1, 9, 0, AppointmentStatus.Completed)   // no note: entered live in the presentation
    ];

    public static async Task SeedAsync(IServiceProvider services)
    {
        await SeedMembersAsync(services);
        await SeedServicesAsync(services);
        await SeedVeterinariansAsync(services);   // needs the services and specialties
        await SeedPetsAsync(services);            // needs the members and veterinarians
        await SeedAppointmentsAsync(services);    // last: needs pets, veterinarians and services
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

    private static async Task SeedAppointmentsAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();
        if (await db.Appointments.AnyAsync())   // only if there are no appointments at all (D62, D79)
            return;

        var appointmentService = services.GetRequiredService<IAppointmentService>();
        var today = ClinicClock.Today;   // read once: every date is relative to the same day

        // Read-only lookups. Missing, renamed or inactive → that demo appointment is skipped (as pets without owner).
        var openDays = (await db.ClinicWorkingHours.AsNoTracking()
            .Where(h => !h.IsClosed).Select(h => h.DayOfWeek).ToListAsync()).ToHashSet();
        var veterinarians = await db.Veterinarians.AsNoTracking()
            .Include(v => v.User).Include(v => v.Availabilities)
            .Where(v => v.IsActive).ToListAsync();
        var clinicServices = await db.Services.AsNoTracking().Where(s => s.IsActive).ToListAsync();
        var pets = await db.Pets.AsNoTracking().Include(p => p.Owner).ToListAsync();

        // Past ones first and saved on their own: the service below uses the same DbContext, and its
        // SaveChanges must not pick up entities added here.
        var ordered = DemoAppointments.OrderBy(d => d.Status == AppointmentStatus.Completed ? 0 : 1);
        foreach (var demo in ordered)
        {
            var pet = pets.FirstOrDefault(p => p.Owner.Email == demo.OwnerEmail && p.Name == demo.PetName);
            var veterinarian = veterinarians.FirstOrDefault(v => v.User.Email == demo.VeterinarianEmail);
            var service = clinicServices.FirstOrDefault(s => s.Name == demo.ServiceName);
            if (pet is null || veterinarian is null || service is null)
                continue;

            // Working days = the veterinarian's availability days on which the clinic is open (Sunday is closed).
            var days = veterinarian.Availabilities.Select(a => a.DayOfWeek).Where(openDays.Contains).ToHashSet();
            if (days.Count == 0)
                continue;

            var start = FindWorkingDay(today, days, demo.Day).ToDateTime(new TimeOnly(demo.Hour, demo.Minute));
            var label = $"{demo.PetName} – {demo.ServiceName} {start:dd.MM HH:mm}";

            if (demo.Status == AppointmentStatus.Completed)
            {
                await AddCompletedAsync(db, demo, pet, veterinarian, service, start);
                continue;
            }

            // Future: the member's booking path (rules 1–6, D71) and the status transitions of §5.2 (D4),
            // so DecidedAt and the rejection reason are filled exactly as in the panels.
            var created = await appointmentService.CreateAsync(
                pet.OwnerId, pet.Id, service.Id, veterinarian.Id, start, demo.OwnerNote);
            EnsureSucceeded(created, label);

            ServiceResult? change = demo.Status switch
            {
                AppointmentStatus.Approved or AppointmentStatus.Rejected => await appointmentService
                    .ChangeStatusByVeterinarianAsync(veterinarian.UserId, created.Value, demo.Status, demo.RejectionReason),
                AppointmentStatus.Cancelled => await appointmentService.CancelByOwnerAsync(pet.OwnerId, created.Value),
                _ => null   // Pending
            };
            if (change is not null)
                EnsureSucceeded(change, label);
        }
    }

    // A past Completed appointment as the service would have left it (D79): snapshot from the service (D10),
    // EndTime = StartTime + duration, created and approved before it took place (UTC, D29).
    // Saved immediately: SeedAppointmentsAsync orders the Completed ones first.
    private static async Task AddCompletedAsync(
        AppDbContext db, DemoAppointment demo, Pet pet, Veterinarian veterinarian, Service service, DateTime start)
    {
        var end = start.AddMinutes(service.DurationMinutes);
        db.Appointments.Add(new Appointment
        {
            PetId = pet.Id,
            VeterinarianId = veterinarian.Id,
            ServiceId = service.Id,
            StartTime = start,
            EndTime = end,
            DurationMinutes = service.DurationMinutes,
            Price = service.Price,
            Status = AppointmentStatus.Completed,
            CreatedAt = ClinicClock.ToUtc(start.AddDays(-5)),
            DecidedAt = ClinicClock.ToUtc(start.AddDays(-4)),
            ExaminationNote = demo.Note is { } note
                ? new ExaminationNote
                {
                    Diagnosis = note.Diagnosis,
                    Treatment = note.Treatment,
                    Notes = note.Notes,
                    CreatedAt = ClinicClock.ToUtc(end)
                }
                : null
        });
        await db.SaveChangesAsync();
    }

    // n > 0: the n-th day AFTER today that is in "days"; n < 0: the n-th day BEFORE today. Today is never returned.
    // Public only so the calculation can be checked for any weekday (test script, Session 06 Step 7).
    public static DateOnly FindWorkingDay(DateOnly today, IReadOnlySet<DayOfWeek> days, int n)
    {
        if (n == 0 || days.Count == 0)
            throw new ArgumentOutOfRangeException(nameof(n), "n sıfır olamaz ve en az bir çalışma günü gerekir.");

        var step = Math.Sign(n);
        var date = today;
        for (var found = 0; found < Math.Abs(n);)
        {
            date = date.AddDays(step);
            if (days.Contains(date.DayOfWeek))
                found++;
        }
        return date;
    }

    private static void EnsureSucceeded(ServiceResult result, string record)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(
                $"Seed hatası – demo kaydı '{record}' oluşturulamadı: {string.Join("; ", result.Errors)}");
    }
}
