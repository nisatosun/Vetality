using Microsoft.EntityFrameworkCore;
using Npgsql;
using Vetality.Web.Data;
using Vetality.Web.Models.Entities;

namespace Vetality.Web.Services;

public class PetService(AppDbContext db, IWebHostEnvironment environment) : IPetService
{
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
