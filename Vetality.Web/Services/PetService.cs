using Microsoft.EntityFrameworkCore;
using Vetality.Web.Data;
using Vetality.Web.Models.Entities;

namespace Vetality.Web.Services;

public class PetService(AppDbContext db) : IPetService
{
    public Task<List<Pet>> GetOwnedAsync(string ownerId) =>
        db.Pets.AsNoTracking()
            .Where(p => p.OwnerId == ownerId)
            .OrderBy(p => p.Name)
            .ToListAsync();

    // Id AND owner in the same query: another member's pet is simply "not found" (D14).
    public Task<Pet?> GetOwnedByIdAsync(string ownerId, int id) =>
        db.Pets.AsNoTracking()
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
            return ServiceResult.Failure(ServiceErrorType.Conflict, "Bu hayvanın randevu kayıtları olduğu için silinemez.");

        // The database deletes the vaccinations (ON DELETE CASCADE), no need to load them.
        db.Pets.Remove(pet);
        await db.SaveChangesAsync();

        // Step 3: delete the photo file here, after SaveChanges (D64, D69).
        return ServiceResult.Success();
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
