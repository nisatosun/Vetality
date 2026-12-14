using Microsoft.EntityFrameworkCore;
using Vetality.Web.Data;
using Vetality.Web.Models.Entities;

namespace Vetality.Web.Services;

public class VaccinationService(AppDbContext db) : IVaccinationService
{
    // D94: "upcoming" = next dose today or later; no grouping by vaccine name, no time window.
    // A null NextDoseDate (no further dose) is never upcoming: null >= today is false.
    public VaccinationSchedule BuildSchedule(IEnumerable<Vaccination> vaccinations)
    {
        var today = ClinicClock.Today;
        var all = vaccinations.ToList();
        return new VaccinationSchedule(
            all.OrderByDescending(v => v.AdministeredDate).ThenByDescending(v => v.Id).ToList(),
            all.Where(v => v.NextDoseDate >= today).OrderBy(v => v.NextDoseDate).ThenBy(v => v.Id).ToList());
    }

    // Id AND petId: a record of another pet is "not found" (same pattern as DeleteAvailabilityAsync).
    public Task<Vaccination?> GetByIdAsync(int petId, int id) =>
        db.Vaccinations.AsNoTracking().SingleOrDefaultAsync(v => v.Id == id && v.PetId == petId);

    public async Task<ServiceResult> CreateAsync(int petId, Vaccination vaccination)
    {
        if (!await db.Pets.AnyAsync(p => p.Id == petId))
            return NotFound();

        // New record: there is no current veterinarian, so an inactive one is never accepted.
        var error = await ValidateAsync(vaccination, currentVeterinarianId: null);
        if (error is not null)
            return ServiceResult.Failure(ServiceErrorType.Validation, error);

        var created = new Vaccination { PetId = petId };
        CopyFields(vaccination, created);
        db.Vaccinations.Add(created);
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> UpdateAsync(int petId, int id, Vaccination updated)
    {
        var vaccination = await db.Vaccinations.SingleOrDefaultAsync(v => v.Id == id && v.PetId == petId);
        if (vaccination is null)
            return NotFound();

        var error = await ValidateAsync(updated, vaccination.VeterinarianId);
        if (error is not null)
            return ServiceResult.Failure(ServiceErrorType.Validation, error);

        CopyFields(updated, vaccination);   // PetId is not copied: a record never moves to another pet
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int petId, int id)
    {
        var deletedRows = await db.Vaccinations
            .Where(v => v.Id == id && v.PetId == petId)
            .ExecuteDeleteAsync();
        return deletedRows == 0 ? NotFound() : ServiceResult.Success();
    }

    // Rules for MVC now and the Veterinarian panel in Session 06 (D4, D67).
    private async Task<string?> ValidateAsync(Vaccination vaccination, int? currentVeterinarianId)
    {
        if (vaccination.AdministeredDate > ClinicClock.Today)
            return "Yapılış tarihi bugünden sonra olamaz.";

        // Compares two fields → server only (D67, as D45). A past next dose is allowed (overdue).
        if (vaccination.NextDoseDate is { } nextDose && nextDose <= vaccination.AdministeredDate)
            return "Sonraki doz tarihi yapılış tarihinden sonra olmalıdır.";

        // null = another clinic / not specified (D40).
        if (vaccination.VeterinarianId is { } veterinarianId)
        {
            var isActive = await db.Veterinarians
                .Where(v => v.Id == veterinarianId)
                .Select(v => (bool?)v.IsActive)
                .SingleOrDefaultAsync();

            if (isActive is null)
                return "Geçerli bir hekim seçin.";

            // D61 logic: an inactive veterinarian cannot be chosen, but a record that already has one keeps it.
            if (isActive == false && veterinarianId != currentVeterinarianId)
                return "Pasif bir hekim seçilemez.";
        }

        return null;
    }

    // Editable fields, without leading/trailing spaces (D60).
    private static void CopyFields(Vaccination from, Vaccination to)
    {
        to.VaccineName = from.VaccineName.Trim();
        to.AdministeredDate = from.AdministeredDate;
        to.NextDoseDate = from.NextDoseDate;
        to.VeterinarianId = from.VeterinarianId;
        to.Notes = from.Notes?.Trim();
    }

    private static ServiceResult NotFound() =>
        ServiceResult.Failure(ServiceErrorType.NotFound, "Aşı kaydı bulunamadı.");
}
