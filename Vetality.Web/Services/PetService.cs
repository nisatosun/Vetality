using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Vetality.Web.Data;
using Vetality.Web.Models.Entities;
using Vetality.Web.Models.Enums;

namespace Vetality.Web.Services;

public class PetService(AppDbContext db, PhotoStorage photos, IVaccinationService vaccinationService) : IPetService
{
    // D27: a Rejected or Cancelled appointment does not open the pet's record.
    private static readonly AppointmentStatus[] VisibleStatuses =
        [AppointmentStatus.Pending, AppointmentStatus.Approved, AppointmentStatus.Completed];

    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public Task<List<Pet>> GetOwnedAsync(string ownerId) =>
        db.Pets.AsNoTracking()
            .Where(p => p.OwnerId == ownerId)
            .OrderBy(p => p.Name)
            .ToListAsync();

    // Id AND owner in the same query: another member's pet is simply "not found" (D14).
    // With the vaccinations: members see them only through this ownership-checked method (D65).
    public Task<Pet?> GetOwnedByIdAsync(string ownerId, int id) =>
        WithVaccinations(db.Pets.AsNoTracking())
            .SingleOrDefaultAsync(p => p.Id == id && p.OwnerId == ownerId);

    // Compared in memory: a member has few pets, and SQL's result for İ/i and I/ı depends on the database
    // collation. With tr-TR "FINDIK" = "fındık", but "findik" is a different name (D102).
    public async Task<ServiceResult<Pet>> FindOwnedByNameAsync(string ownerId, string name)
    {
        var pets = await GetOwnedAsync(ownerId);   // the ownership filter: no other member's pet gets past here (S8)
        if (pets.Count == 0)
            return ServiceResult<Pet>.Failure(ServiceErrorType.NotFound, "Kayıtlı hayvanınız yok.");

        var wanted = name?.Trim();
        var matches = pets.Where(p => string.Compare(p.Name, wanted, Turkish, CompareOptions.IgnoreCase) == 0).ToList();
        return matches.Count switch
        {
            1 => ServiceResult<Pet>.Success(matches[0]),
            0 => ServiceResult<Pet>.Failure(ServiceErrorType.NotFound,
                $"Bu adla kayıtlı bir hayvanınız bulunamadı. Hayvanlarınız: {Describe(pets)}."),
            _ => ServiceResult<Pet>.Failure(ServiceErrorType.Validation,
                $"Bu adla birden fazla hayvanınız var, hangisi olduğu belirlenemedi: {Describe(matches)}.")
        };
    }

    // "Pamuk (Kedi, Van Kedisi), Karabaş (Köpek)"
    private static string Describe(IEnumerable<Pet> pets) =>
        string.Join(", ", pets.Select(p => string.IsNullOrEmpty(p.Breed)
            ? $"{p.Name} ({p.Species.GetDisplayName()})"
            : $"{p.Name} ({p.Species.GetDisplayName()}, {p.Breed})"));

    public async Task<ServiceResult<int>> CreateAsync(string ownerId, Pet pet, IFormFile? photo = null)
    {
        var error = Validate(pet);
        if (error is not null)
            return ServiceResult<int>.Failure(ServiceErrorType.Validation, error);

        // A new entity with only the allowed fields: the owner comes from the parameter.
        var created = new Pet { OwnerId = ownerId };
        CopyFields(pet, created);
        db.Pets.Add(created);

        var saved = await SaveWithPhotoAsync(created, photo);
        return saved.Succeeded
            ? ServiceResult<int>.Success(created.Id)   // EF fills Id after the INSERT
            : ServiceResult<int>.Failure(saved.ErrorType!.Value, [.. saved.Errors]);
    }

    public async Task<ServiceResult> UpdateAsync(string ownerId, int id, Pet updated, IFormFile? photo = null)
    {
        var pet = await db.Pets.SingleOrDefaultAsync(p => p.Id == id && p.OwnerId == ownerId);
        if (pet is null)
            return ServiceResult.Failure(ServiceErrorType.NotFound, "Hayvan bulunamadı.");

        var error = Validate(updated);
        if (error is not null)
            return ServiceResult.Failure(ServiceErrorType.Validation, error);

        CopyFields(updated, pet);   // OwnerId is not among the copied fields
        return await SaveWithPhotoAsync(pet, photo);
    }

    public async Task<ServiceResult> DeleteAsync(string ownerId, int id)
    {
        var pet = await db.Pets.SingleOrDefaultAsync(p => p.Id == id && p.OwnerId == ownerId);
        if (pet is null)
            return ServiceResult.Failure(ServiceErrorType.NotFound, "Hayvan bulunamadı.");

        // Any status counts: appointment history is a medical record (D20).
        if (await db.Appointments.AnyAsync(a => a.PetId == id))
            return HasAppointments();

        // The database deletes the vaccinations (ON DELETE CASCADE), no need to load them.
        db.Pets.Remove(pet);
        try
        {
            await db.SaveChangesAsync();
        }
        // An appointment was booked between the check above and this DELETE: the Restrict FK
        // refuses it (23503) → same message as the check (D71, D69).
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            db.ChangeTracker.Clear();
            return HasAppointments();
        }

        // After SaveChanges: if the delete had failed, the record would still need its file (D64, D69).
        photos.TryDelete(pet.PhotoPath);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> SetPhotoAsync(string ownerId, int id, IFormFile? photo)
    {
        var pet = await db.Pets.SingleOrDefaultAsync(p => p.Id == id && p.OwnerId == ownerId);
        if (pet is null)
            return ServiceResult.Failure(ServiceErrorType.NotFound, "Hayvan bulunamadı.");

        return photo is null
            ? ServiceResult.Failure(ServiceErrorType.Validation, "Bir fotoğraf dosyası seçin.")
            : await SaveWithPhotoAsync(pet, photo);
    }

    // Saves the pet, with a new photo if one was sent (D119). Order (D64): new file, then the record, then the old file.
    // A refused photo stops everything: nothing is saved.
    private async Task<ServiceResult> SaveWithPhotoAsync(Pet pet, IFormFile? photo)
    {
        if (photo is null)
        {
            await db.SaveChangesAsync();
            return ServiceResult.Success();
        }

        var saved = await photos.SaveAsync(photo);
        if (!saved.Succeeded)
            return saved;

        var oldFileName = pet.PhotoPath;
        pet.PhotoPath = saved.Value;
        try
        {
            await db.SaveChangesAsync();
        }
        catch
        {
            photos.TryDelete(saved.Value);   // the record does not point to it → remove it
            throw;
        }

        photos.TryDelete(oldFileName);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> RemovePhotoAsync(string ownerId, int id)
    {
        var pet = await db.Pets.SingleOrDefaultAsync(p => p.Id == id && p.OwnerId == ownerId);
        if (pet is null)
            return ServiceResult.Failure(ServiceErrorType.NotFound, "Hayvan bulunamadı.");

        var fileName = pet.PhotoPath;
        if (fileName is null)
            return ServiceResult.Success();

        // Record first, then the file: the database never points to a missing file.
        pet.PhotoPath = null;
        await db.SaveChangesAsync();
        photos.TryDelete(fileName);
        return ServiceResult.Success();
    }

    public async Task<PetPhoto?> GetPhotoAsync(string ownerId, int id) =>
        photos.Find(await db.Pets
            .Where(p => p.Id == id && p.OwnerId == ownerId)
            .Select(p => p.PhotoPath)
            .SingleOrDefaultAsync());

    // ---------- Admin only (D66): no ownership check ----------

    public Task<List<Pet>> GetAllForAdminAsync() =>
        db.Pets.AsNoTracking()
            .Include(p => p.Owner)
            .OrderBy(p => p.Owner.FirstName).ThenBy(p => p.Owner.LastName).ThenBy(p => p.Name)
            .ToListAsync();

    public Task<Pet?> GetByIdForAdminAsync(int id) =>
        WithVaccinations(db.Pets.AsNoTracking())
            .Include(p => p.Owner)
            .SingleOrDefaultAsync(p => p.Id == id);

    // Vaccinations (F9) newest first, with the veterinarian's name; used by both details queries.
    private static IQueryable<Pet> WithVaccinations(IQueryable<Pet> pets) =>
        pets.Include(p => p.Vaccinations
                .OrderByDescending(v => v.AdministeredDate).ThenByDescending(v => v.Id))
            .ThenInclude(v => v.Veterinarian!)
            .ThenInclude(v => v.User);

    public async Task<PetPhoto?> GetPhotoForAdminAsync(int id) =>
        photos.Find(await db.Pets
            .Where(p => p.Id == id)
            .Select(p => p.PhotoPath)
            .SingleOrDefaultAsync());

    // ---------- Veterinarian panel (D27, D76) ----------

    // The one D27 check used by every Veterinarian method: the signed-in user's veterinarian profile,
    // only if it is active (D80a) and has a visible appointment with this pet. null → "not found".
    private Task<VeterinarianRef?> GetVeterinarianWithAccessAsync(string userId, int petId) =>
        db.Veterinarians
            .Where(v => v.UserId == userId && v.IsActive
                && v.Appointments.Any(a => a.PetId == petId && VisibleStatuses.Contains(a.Status)))
            .Select(v => new VeterinarianRef(v.Id, v.User.FirstName + " " + v.User.LastName))
            .SingleOrDefaultAsync();

    private sealed record VeterinarianRef(int Id, string Name);

    public async Task<VeterinarianPetAccess?> GetByIdForVeterinarianAsync(string userId, int id)
    {
        var veterinarian = await GetVeterinarianWithAccessAsync(userId, id);
        if (veterinarian is null)
            return null;

        var pet = await WithVaccinations(db.Pets.AsNoTracking()).SingleOrDefaultAsync(p => p.Id == id);
        if (pet is null)
            return null;

        // Only the owner's name is read (D84, D121): the e-mail never leaves the database here.
        var ownerName = await db.Pets.Where(p => p.Id == id)
            .Select(p => p.Owner.FirstName + " " + p.Owner.LastName)
            .SingleAsync();
        return new VeterinarianPetAccess(pet, veterinarian.Id, veterinarian.Name, ownerName);
    }

    public async Task<PetPhoto?> GetPhotoForVeterinarianAsync(string userId, int id) =>
        await GetVeterinarianWithAccessAsync(userId, id) is null ? null : await GetPhotoForAdminAsync(id);

    public async Task<Vaccination?> GetOwnVaccinationForVeterinarianAsync(string userId, int petId, int id)
    {
        var veterinarian = await GetVeterinarianWithAccessAsync(userId, petId);
        if (veterinarian is null)
            return null;

        // GetByIdAsync matches Id AND petId: a record of another pet is null (D65).
        var vaccination = await vaccinationService.GetByIdAsync(petId, id);
        return vaccination?.VeterinarianId == veterinarian.Id ? vaccination : null;   // D76
    }

    public async Task<ServiceResult> AddVaccinationByVeterinarianAsync(string userId, int petId, Vaccination vaccination)
    {
        var veterinarian = await GetVeterinarianWithAccessAsync(userId, petId);
        if (veterinarian is null)
            return PetNotFound();

        // Overposting (S8): whatever the form sent, the record is this veterinarian's and this pet's.
        vaccination.VeterinarianId = veterinarian.Id;
        vaccination.PetId = petId;
        return await vaccinationService.CreateAsync(petId, vaccination);
    }

    public async Task<ServiceResult> UpdateVaccinationByVeterinarianAsync(string userId, int petId, int id, Vaccination updated)
    {
        var existing = await GetOwnVaccinationForVeterinarianAsync(userId, petId, id);
        if (existing is null)
            return VaccinationNotFound();   // not visible, another pet's or another veterinarian's record (D14, D76)

        updated.VeterinarianId = existing.VeterinarianId;   // = this veterinarian; cannot be handed to another
        updated.PetId = petId;
        return await vaccinationService.UpdateAsync(petId, id, updated);
    }

    public async Task<ServiceResult> DeleteVaccinationByVeterinarianAsync(string userId, int petId, int id)
    {
        if (await GetOwnVaccinationForVeterinarianAsync(userId, petId, id) is null)
            return VaccinationNotFound();

        return await vaccinationService.DeleteAsync(petId, id);
    }

    private static ServiceResult PetNotFound() =>
        ServiceResult.Failure(ServiceErrorType.NotFound, "Hayvan bulunamadı.");

    private static ServiceResult VaccinationNotFound() =>
        ServiceResult.Failure(ServiceErrorType.NotFound, "Aşı kaydı bulunamadı.");

    private static ServiceResult HasAppointments() =>
        ServiceResult.Failure(ServiceErrorType.Conflict, "Bu hayvanın randevu kayıtları olduğu için silinemez.");

    // Rules that must hold for MVC, API and MCP alike (D4, D67). Messages match the form's.
    private static string? Validate(Pet pet)
    {
        // An enum variable can hold any int (e.g. 99 sent by hand).
        if (!Enum.IsDefined(pet.Species))
            return "Geçerli bir tür seçin.";

        if (pet.BirthDate > ClinicClock.Today)
            return "Doğum tarihi bugünden sonra olamaz.";

        if (pet.WeightKg < 0.01m || pet.WeightKg > 999.99m)   // column numeric(5,2) (D44)
            return "Kilo (kg) 0,01 ile 999,99 arasında olmalıdır.";

        // PostgreSQL would silently round 12.345 to 12.35 (D63).
        if (decimal.Round(pet.WeightKg, 2) != pet.WeightKg)
            return "En fazla iki ondalık basamak girilebilir.";

        return null;
    }

    // Editable fields, without leading/trailing spaces (D60). Used by create and update.
    private static void CopyFields(Pet from, Pet to)
    {
        to.Name = from.Name.Trim();
        to.Species = from.Species;
        to.Breed = from.Breed?.Trim();
        to.BirthDate = from.BirthDate;
        to.WeightKg = from.WeightKg;
    }
}
