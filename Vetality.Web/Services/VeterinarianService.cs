using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Vetality.Web.Authorization;
using Vetality.Web.Data;
using Vetality.Web.Models.Entities;

namespace Vetality.Web.Services;

public class VeterinarianService(AppDbContext db, UserManager<ApplicationUser> userManager, PhotoStorage photos) : IVeterinarianService
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public Task<List<Veterinarian>> GetAllAsync() =>
        db.Veterinarians.AsNoTracking()
            .Include(v => v.User)
            .Include(v => v.Specialties).ThenInclude(s => s.Specialty)
            .Include(v => v.ServiceOfferings).ThenInclude(o => o.Service)
            .AsSplitQuery()
            .OrderBy(v => v.User.FirstName).ThenBy(v => v.User.LastName)
            .ToListAsync();

    // LINQ filters (S9): each optional filter adds one Where; EF turns them into one SQL query.
    public Task<List<Veterinarian>> GetActiveAsync(int? specialtyId, int? serviceId)
    {
        var query = db.Veterinarians.AsNoTracking().Where(v => v.IsActive);

        if (specialtyId is not null)
            query = query.Where(v => v.Specialties.Any(s => s.SpecialtyId == specialtyId));
        if (serviceId is not null)
            query = query.Where(v => v.ServiceOfferings.Any(o => o.ServiceId == serviceId && o.Service.IsActive));

        return query
            .Include(v => v.User)
            .Include(v => v.Specialties).ThenInclude(s => s.Specialty)
            .Include(v => v.ServiceOfferings.Where(o => o.Service.IsActive)).ThenInclude(o => o.Service)
            .AsSplitQuery()
            .OrderBy(v => v.User.FirstName).ThenBy(v => v.User.LastName)
            .ToListAsync();
    }

    public Task<Veterinarian?> GetByIdAsync(int id) =>
        WithProfile().SingleOrDefaultAsync(v => v.Id == id);

    // An inactive veterinarian gets nothing in their own panel (D80a).
    public Task<Veterinarian?> GetOwnAsync(string userId) =>
        WithProfile().SingleOrDefaultAsync(v => v.UserId == userId && v.IsActive);

    private IQueryable<Veterinarian> WithProfile() =>
        db.Veterinarians.AsNoTracking()
            .Include(v => v.User)
            .Include(v => v.Specialties).ThenInclude(s => s.Specialty)
            .Include(v => v.ServiceOfferings).ThenInclude(o => o.Service)
            // Monday first, as in ClinicService: (day + 6) % 7 makes Monday 0 and Sunday 6.
            .Include(v => v.Availabilities
                .OrderBy(a => ((int)a.DayOfWeek + 6) % 7).ThenBy(a => a.StartTime))
            .AsSplitQuery();   // one query per list, instead of one join that repeats the rows

    public async Task<ServiceResult> CreateAsync(Veterinarian veterinarian, string password, IFormFile? photo = null)
    {
        var created = new Veterinarian { User = new ApplicationUser { CreatedAt = DateTime.UtcNow } };
        CopyFields(veterinarian, created);

        // Three writes, one transaction (same pattern as AccountService): returning or failing
        // before CommitAsync rolls everything back.
        await using var transaction = await db.Database.BeginTransactionAsync();

        // Password rules (D45) and unique e-mail (D46) are checked here by Identity.
        var userResult = await userManager.CreateAsync(created.User, password);
        if (!userResult.Succeeded)
            return IdentityFailure(userResult);

        var roleResult = await userManager.AddToRoleAsync(created.User, Roles.Veteriner);
        if (!roleResult.Succeeded)
            return IdentityFailure(roleResult);

        await SetSpecialtiesAsync(veterinarian, created);
        await SetServicesAsync(veterinarian.ServiceOfferings.Select(o => o.ServiceId).ToList(), created);

        // Last check before saving: a refused photo rolls back the account too.
        if (photo is not null)
        {
            var saved = await photos.SaveAsync(photo);
            if (!saved.Succeeded)
                return saved;
            created.PhotoPath = saved.Value;
        }

        try
        {
            db.Veterinarians.Add(created);   // EF fills UserId from created.User
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            photos.TryDelete(created.PhotoPath);   // no record points to it
            throw;
        }
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> UpdateAsync(int id, Veterinarian updated, IFormFile? photo = null)
    {
        var veterinarian = await FindWithUserAsync(id);
        if (veterinarian is null)
            return NotFound();

        // Current specialties must be loaded, so that EF can see which ones were added or removed.
        // Services are not touched here: they have their own page (D119).
        await db.Entry(veterinarian).Collection(v => v.Specialties).LoadAsync();

        CopyFields(updated, veterinarian);
        await SetSpecialtiesAsync(updated, veterinarian);

        // Order as in PetService (D64): new file, then the record, then the old file.
        var oldFileName = veterinarian.PhotoPath;
        if (photo is not null)
        {
            var saved = await photos.SaveAsync(photo);
            if (!saved.Succeeded)
                return saved;
            veterinarian.PhotoPath = saved.Value;
        }

        // Checks that the e-mail is unique, then calls SaveChanges on the same AppDbContext:
        // the user, the profile and the specialties are saved together, or not at all.
        var result = await userManager.UpdateAsync(veterinarian.User);
        if (photo is not null)
            photos.TryDelete(result.Succeeded ? oldFileName : veterinarian.PhotoPath);
        return result.Succeeded ? ServiceResult.Success() : IdentityFailure(result);
    }

    public async Task<ServiceResult> UpdateServicesAsync(int id, List<int> serviceIds)
    {
        var veterinarian = await db.Veterinarians.Include(v => v.ServiceOfferings).SingleOrDefaultAsync(v => v.Id == id);
        if (veterinarian is null)
            return NotFound();

        await SetServicesAsync(serviceIds, veterinarian);
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<PetPhoto?> GetPhotoAsync(int id) =>
        photos.Find(await db.Veterinarians.Where(v => v.Id == id).Select(v => v.PhotoPath).SingleOrDefaultAsync());

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var veterinarian = await FindWithUserAsync(id);
        if (veterinarian is null)
            return NotFound();

        // Vaccinations count too: "who gave this vaccine" must not be lost (D40).
        var isReferenced = await db.Appointments.AnyAsync(a => a.VeterinarianId == id)
            || await db.Vaccinations.AnyAsync(v => v.VeterinarianId == id);

        if (isReferenced)
        {
            veterinarian.IsActive = false;
        }
        else
        {
            db.Veterinarians.Remove(veterinarian);
            db.Users.Remove(veterinarian.User);   // no login account without a profile (D56)
        }

        // One SaveChanges = one transaction: profile and user are deleted together.
        await db.SaveChangesAsync();
        if (!isReferenced)
            photos.TryDelete(veterinarian.PhotoPath);
        return ServiceResult.Success();
    }

    // Clinic working hours are not checked here but when an appointment is made (D58).
    public async Task<ServiceResult> AddAvailabilityAsync(VeterinarianAvailability availability)
    {
        var error = CheckWindow(availability);
        if (error is not null)
            return ServiceResult.Failure(ServiceErrorType.Validation, error);

        if (!await db.Veterinarians.AnyAsync(v => v.Id == availability.VeterinarianId))
            return NotFound();

        var sameDay = await db.VeterinarianAvailabilities.AsNoTracking()
            .Where(a => a.VeterinarianId == availability.VeterinarianId && a.DayOfWeek == availability.DayOfWeek)
            .OrderBy(a => a.StartTime)
            .ToListAsync();
        if (sameDay.FirstOrDefault(a => Touches(a, availability)) is { } existing)
            return ServiceResult.Failure(
                ServiceErrorType.Conflict,
                $"Bu aralık, kayıtlı {existing.StartTime:HH:mm}–{existing.EndTime:HH:mm} aralığıyla çakışıyor veya ona bitişik. " +
                "Önce onu silin, sonra tek aralık olarak ekleyin.");

        db.VeterinarianAvailabilities.Add(availability);
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    // The whole week at once (D121). Same window rules as AddAvailabilityAsync (D58), checked inside the posted list.
    public async Task<ServiceResult> SaveOwnWeekAsync(string userId, List<VeterinarianAvailability> week)
    {
        var veterinarian = await db.Veterinarians.Include(v => v.Availabilities)
            .SingleOrDefaultAsync(v => v.UserId == userId && v.IsActive);   // own profile only, and active (S8, D80a)
        if (veterinarian is null)
            return NotFound();

        for (var i = 0; i < week.Count; i++)
        {
            var error = CheckWindow(week[i]);
            if (error is null && week.Take(i).Any(a => a.DayOfWeek == week[i].DayOfWeek && Touches(a, week[i])))
                error = "Aynı günün aralıkları çakışmamalı veya bitişik olmamalıdır.";
            if (error is not null)
                return ServiceResult.Failure(ServiceErrorType.Validation,
                    Enum.IsDefined(week[i].DayOfWeek) ? $"{Turkish.DateTimeFormat.GetDayName(week[i].DayOfWeek)}: {error}" : error);
        }

        // Unchanged windows keep their row; EF deletes the ones left out and inserts the new ones, in one SaveChanges.
        veterinarian.Availabilities = week
            .Select(w => veterinarian.Availabilities.FirstOrDefault(a =>
                    a.DayOfWeek == w.DayOfWeek && a.StartTime == w.StartTime && a.EndTime == w.EndTime)
                ?? new VeterinarianAvailability { DayOfWeek = w.DayOfWeek, StartTime = w.StartTime, EndTime = w.EndTime })
            .ToList();
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    private static string? CheckWindow(VeterinarianAvailability availability)
    {
        // An enum variable can hold any int (e.g. 99); such a day would never match a date.
        if (!Enum.IsDefined(availability.DayOfWeek))
            return "Geçerli bir gün seçin.";
        if (availability.StartTime >= availability.EndTime)
            return "Başlangıç saati bitiş saatinden önce olmalıdır.";
        return null;
    }

    // "<=" and ">=" also find adjacent windows: an appointment must fit in ONE window,
    // so 09-12 + 12-14 would wrongly refuse 11:45-12:15 (D58).
    private static bool Touches(VeterinarianAvailability a, VeterinarianAvailability b) =>
        a.StartTime <= b.EndTime && a.EndTime >= b.StartTime;

    public async Task<ServiceResult> DeleteAvailabilityAsync(int veterinarianId, int availabilityId)
    {
        var deletedRows = await db.VeterinarianAvailabilities
            .Where(a => a.Id == availabilityId && a.VeterinarianId == veterinarianId)
            .ExecuteDeleteAsync();
        return deletedRows == 0
            ? ServiceResult.Failure(ServiceErrorType.NotFound, "Müsaitlik aralığı bulunamadı.")
            : ServiceResult.Success();
    }

    private Task<Veterinarian?> FindWithUserAsync(int id) =>
        db.Veterinarians.Include(v => v.User).SingleOrDefaultAsync(v => v.Id == id);

    // Editable fields, without leading/trailing spaces (D60). Used by create and update.
    private static void CopyFields(Veterinarian from, Veterinarian to)
    {
        to.Title = from.Title.Trim();
        to.Bio = from.Bio?.Trim();
        to.IsActive = from.IsActive;

        to.User.FirstName = from.User.FirstName.Trim();
        to.User.LastName = from.User.LastName.Trim();
        to.User.PhoneNumber = from.User.PhoneNumber?.Trim();
        to.User.Email = from.User.Email?.Trim();
        to.User.UserName = to.User.Email;   // user name = e-mail (D46)
    }

    // Specialties (F4). Only changes the entity; the caller saves.
    // The ids to save are read from the database, so an id that does not exist is ignored.
    private async Task SetSpecialtiesAsync(Veterinarian from, Veterinarian to)
    {
        var selected = from.Specialties.Select(s => s.SpecialtyId).ToList();
        var specialtyIds = await db.Specialties
            .Where(s => selected.Contains(s.Id))
            .Select(s => s.Id)
            .ToListAsync();

        // Existing rows are reused; EF inserts the new ones and deletes the ones left out.
        to.Specialties = specialtyIds
            .Select(id => to.Specialties.FirstOrDefault(s => s.SpecialtyId == id)
                ?? new VeterinarianSpecialty { SpecialtyId = id })
            .ToList();
    }

    // Services (F5), same method.
    private async Task SetServicesAsync(List<int> selected, Veterinarian to)
    {
        var current = to.ServiceOfferings.Select(o => o.ServiceId).ToList();

        // Active service: the form decides. Inactive service: the current assignment stays as it is (D61).
        var serviceIds = await db.Services
            .Where(s => s.IsActive ? selected.Contains(s.Id) : current.Contains(s.Id))
            .Select(s => s.Id)
            .ToListAsync();

        to.ServiceOfferings = serviceIds
            .Select(id => to.ServiceOfferings.FirstOrDefault(o => o.ServiceId == id)
                ?? new VeterinarianServiceOffering { ServiceId = id })
            .ToList();
    }

    // Distinct: an existing e-mail produces two errors with the same text.
    private static ServiceResult IdentityFailure(IdentityResult result) =>
        ServiceResult.Failure(
            ServiceErrorType.Validation,
            result.Errors.Select(e => e.Description).Distinct().ToArray());

    private static ServiceResult NotFound() =>
        ServiceResult.Failure(ServiceErrorType.NotFound, "Veteriner hekim bulunamadı.");
}
