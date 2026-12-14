using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Vetality.Web.Authorization;
using Vetality.Web.Data;
using Vetality.Web.Models.Entities;

namespace Vetality.Web.Services;

public class VeterinarianService(AppDbContext db, UserManager<ApplicationUser> userManager) : IVeterinarianService
{
    public Task<List<Veterinarian>> GetAllAsync() =>
        db.Veterinarians.AsNoTracking()
            .Include(v => v.User)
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
        db.Veterinarians.AsNoTracking()
            .Include(v => v.User)
            .Include(v => v.Specialties).ThenInclude(s => s.Specialty)
            .Include(v => v.ServiceOfferings).ThenInclude(o => o.Service)
            // Monday first, as in ClinicService: (day + 6) % 7 makes Monday 0 and Sunday 6.
            .Include(v => v.Availabilities
                .OrderBy(a => ((int)a.DayOfWeek + 6) % 7).ThenBy(a => a.StartTime))
            .AsSplitQuery()   // one query per list, instead of one join that repeats the rows
            .SingleOrDefaultAsync(v => v.Id == id);

    public async Task<ServiceResult> CreateAsync(Veterinarian veterinarian, string password)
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

        await SetAssignmentsAsync(veterinarian, created);
        db.Veterinarians.Add(created);   // EF fills UserId from created.User
        await db.SaveChangesAsync();

        await transaction.CommitAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> UpdateAsync(int id, Veterinarian updated)
    {
        var veterinarian = await FindWithUserAsync(id);
        if (veterinarian is null)
            return NotFound();

        // Current assignments must be loaded, so that EF can see which ones were added or removed.
        await db.Entry(veterinarian).Collection(v => v.Specialties).LoadAsync();
        await db.Entry(veterinarian).Collection(v => v.ServiceOfferings).LoadAsync();

        CopyFields(updated, veterinarian);
        await SetAssignmentsAsync(updated, veterinarian);

        // Checks that the e-mail is unique, then calls SaveChanges on the same AppDbContext:
        // the user, the profile and the assignments are saved together, or not at all.
        var result = await userManager.UpdateAsync(veterinarian.User);
        return result.Succeeded ? ServiceResult.Success() : IdentityFailure(result);
    }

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
        return ServiceResult.Success();
    }

    // Clinic working hours are not checked here but when an appointment is made (D58).
    public async Task<ServiceResult> AddAvailabilityAsync(VeterinarianAvailability availability)
    {
        // An enum variable can hold any int (e.g. 99); such a day would never match a date.
        if (!Enum.IsDefined(availability.DayOfWeek))
            return ServiceResult.Failure(ServiceErrorType.Validation, "Geçerli bir gün seçin.");

        if (availability.StartTime >= availability.EndTime)
            return ServiceResult.Failure(ServiceErrorType.Validation, "Başlangıç saati bitiş saatinden önce olmalıdır.");

        if (!await db.Veterinarians.AnyAsync(v => v.Id == availability.VeterinarianId))
            return NotFound();

        // "<=" and ">=" also reject adjacent windows: an appointment must fit in ONE window,
        // so 09-12 + 12-14 would wrongly refuse 11:45-12:15 (D58).
        var existing = await db.VeterinarianAvailabilities.AsNoTracking()
            .Where(a => a.VeterinarianId == availability.VeterinarianId
                && a.DayOfWeek == availability.DayOfWeek
                && availability.StartTime <= a.EndTime
                && availability.EndTime >= a.StartTime)
            .OrderBy(a => a.StartTime)
            .FirstOrDefaultAsync();
        if (existing is not null)
            return ServiceResult.Failure(
                ServiceErrorType.Conflict,
                $"Bu aralık, kayıtlı {existing.StartTime:HH:mm}–{existing.EndTime:HH:mm} aralığıyla çakışıyor veya ona bitişik. " +
                "Önce onu silin, sonra tek aralık olarak ekleyin.");

        db.VeterinarianAvailabilities.Add(availability);
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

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

    // Specialties (F4) and services (F5). Only changes the entity; the caller saves.
    // The ids to save are read from the database, so an id that does not exist is ignored.
    private async Task SetAssignmentsAsync(Veterinarian from, Veterinarian to)
    {
        var selectedSpecialties = from.Specialties.Select(s => s.SpecialtyId).ToList();
        var selectedServices = from.ServiceOfferings.Select(o => o.ServiceId).ToList();
        var currentServices = to.ServiceOfferings.Select(o => o.ServiceId).ToList();

        var specialtyIds = await db.Specialties
            .Where(s => selectedSpecialties.Contains(s.Id))
            .Select(s => s.Id)
            .ToListAsync();

        // Active service: the form decides. Inactive service: the current assignment stays as it is (D61).
        var serviceIds = await db.Services
            .Where(s => s.IsActive ? selectedServices.Contains(s.Id) : currentServices.Contains(s.Id))
            .Select(s => s.Id)
            .ToListAsync();

        // Existing rows are reused; EF inserts the new ones and deletes the ones left out.
        to.Specialties = specialtyIds
            .Select(id => to.Specialties.FirstOrDefault(s => s.SpecialtyId == id)
                ?? new VeterinarianSpecialty { SpecialtyId = id })
            .ToList();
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
