using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Vetality.Web.Data;
using Vetality.Web.Models.Entities;
using Vetality.Web.Models.Enums;

namespace Vetality.Web.Services;

public class PetService(AppDbContext db, IWebHostEnvironment environment, IVaccinationService vaccinationService) : IPetService
{
    // D27: a Rejected or Cancelled appointment does not open the pet's record.
    private static readonly AppointmentStatus[] VisibleStatuses =
        [AppointmentStatus.Pending, AppointmentStatus.Approved, AppointmentStatus.Completed];

    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    private const long MaxPhotoBytes = 2 * 1024 * 1024;   // 2 MB (D64)

    // Outside wwwroot, so a photo is only reachable through the ownership-checked Photo action (D64, S8).
    private string PhotoFolder => Path.Combine(environment.ContentRootPath, "App_Data", "uploads");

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

    public async Task<ServiceResult<int>> CreateAsync(string ownerId, Pet pet)
    {
        var error = Validate(pet);
        if (error is not null)
            return ServiceResult<int>.Failure(ServiceErrorType.Validation, error);

        // A new entity with only the allowed fields: the owner comes from the parameter.
        var created = new Pet { OwnerId = ownerId };
        CopyFields(pet, created);

        db.Pets.Add(created);
        await db.SaveChangesAsync();
        return ServiceResult<int>.Success(created.Id);   // EF fills Id after the INSERT
    }

    public async Task<ServiceResult> UpdateAsync(string ownerId, int id, Pet updated)
    {
        var pet = await db.Pets.SingleOrDefaultAsync(p => p.Id == id && p.OwnerId == ownerId);
        if (pet is null)
            return ServiceResult.Failure(ServiceErrorType.NotFound, "Hayvan bulunamadı.");

        var error = Validate(updated);
        if (error is not null)
            return ServiceResult.Failure(ServiceErrorType.Validation, error);

        CopyFields(updated, pet);   // OwnerId is not among the copied fields
        await db.SaveChangesAsync();
        return ServiceResult.Success();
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
        TryDeleteFile(pet.PhotoPath);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> SetPhotoAsync(string ownerId, int id, IFormFile? photo)
    {
        var pet = await db.Pets.SingleOrDefaultAsync(p => p.Id == id && p.OwnerId == ownerId);
        if (pet is null)
            return ServiceResult.Failure(ServiceErrorType.NotFound, "Hayvan bulunamadı.");

        if (photo is null || photo.Length == 0)
            return ServiceResult.Failure(ServiceErrorType.Validation, "Bir fotoğraf dosyası seçin.");
        if (photo.Length > MaxPhotoBytes)
            return ServiceResult.Failure(ServiceErrorType.Validation, "Fotoğraf en fazla 2 MB olabilir.");

        // The user's file name and Content-Type are never used: both can be anything.
        var extension = await DetectImageExtensionAsync(photo);
        if (extension is null)
            return ServiceResult.Failure(ServiceErrorType.Validation, "Yalnızca JPEG veya PNG fotoğraf yüklenebilir.");

        // Random name (D9): no user text reaches the path, and names cannot be guessed.
        var fileName = Guid.NewGuid().ToString("N") + extension;
        Directory.CreateDirectory(PhotoFolder);   // does nothing if it already exists
        await using (var file = new FileStream(Path.Combine(PhotoFolder, fileName), FileMode.CreateNew))
        {
            await photo.CopyToAsync(file);   // opens a new read stream, from the first byte
        }

        // Order (D64): new file first, then the record, then the old file.
        var oldFileName = pet.PhotoPath;
        pet.PhotoPath = fileName;
        try
        {
            await db.SaveChangesAsync();
        }
        catch
        {
            TryDeleteFile(fileName);   // the record does not point to it → remove it
            throw;
        }

        TryDeleteFile(oldFileName);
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
        TryDeleteFile(fileName);
        return ServiceResult.Success();
    }

    public async Task<PetPhoto?> GetPhotoAsync(string ownerId, int id) =>
        ToPhoto(await db.Pets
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
        ToPhoto(await db.Pets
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

        // No Owner: the pet page shows no owner details (D77, D84).
        var pet = await WithVaccinations(db.Pets.AsNoTracking()).SingleOrDefaultAsync(p => p.Id == id);
        return pet is null ? null : new VeterinarianPetAccess(pet, veterinarian.Id, veterinarian.Name);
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

    // Shared by the member and Admin photo methods: file name → full path + MIME type.
    // null when there is no photo or the file is missing on disk.
    private PetPhoto? ToPhoto(string? fileName)
    {
        if (fileName is null)
            return null;

        var path = Path.Combine(PhotoFolder, fileName);
        if (!File.Exists(path))
            return null;

        // The extension was decided from the file's own bytes when it was saved.
        return new PetPhoto(path, fileName.EndsWith(".png") ? "image/png" : "image/jpeg");
    }

    // Reads the "magic number" at the start of the file: the real type, whatever its name says.
    // JPEG: FF D8 FF · PNG: 89 50 4E 47 0D 0A 1A 0A. Anything else → null.
    private static async Task<string?> DetectImageExtensionAsync(IFormFile photo)
    {
        var header = new byte[8];
        await using var stream = photo.OpenReadStream();
        var read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);

        if (read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
            return ".jpg";
        if (read == 8 && header.SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
            return ".png";
        return null;
    }

    // A file that cannot be deleted does not make the operation fail (D64): at worst an unused file remains.
    private static ServiceResult HasAppointments() =>
        ServiceResult.Failure(ServiceErrorType.Conflict, "Bu hayvanın randevu kayıtları olduğu için silinemez.");

    private void TryDeleteFile(string? fileName)
    {
        if (fileName is null)
            return;
        try
        {
            File.Delete(Path.Combine(PhotoFolder, fileName));   // no error if it does not exist
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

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
