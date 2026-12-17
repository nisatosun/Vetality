using Microsoft.EntityFrameworkCore;
using Vetality.Web.Data;
using Vetality.Web.Models.Entities;

namespace Vetality.Web.Services;

public class ServiceCatalogService(AppDbContext db) : IServiceCatalogService
{
    public Task<List<Service>> GetAllAsync() =>
        db.Services.AsNoTracking().OrderBy(s => s.Name).ToListAsync();

    public Task<Service?> GetByIdAsync(int id) =>
        db.Services.AsNoTracking().SingleOrDefaultAsync(s => s.Id == id);

    public async Task<ServiceResult> CreateAsync(Service service)
    {
        if (HasTooManyDecimals(service.Price))
            return TooManyDecimals();

        // Texts are stored without leading/trailing spaces (D60).
        service.Name = service.Name.Trim();
        service.Description = service.Description?.Trim();

        db.Services.Add(service);
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> UpdateAsync(int id, Service updated)
    {
        var service = await db.Services.FindAsync(id);
        if (service is null)
            return NotFound();

        if (HasTooManyDecimals(updated.Price))
            return TooManyDecimals();

        // Past appointments are not affected: they keep their own duration and price (D10).
        service.Name = updated.Name.Trim();
        service.Description = updated.Description?.Trim();
        service.DurationMinutes = updated.DurationMinutes;
        service.Price = updated.Price;
        service.IsActive = updated.IsActive;

        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> SetActiveAsync(int id, bool isActive)
    {
        var updatedRows = await db.Services.Where(s => s.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsActive, isActive));
        return updatedRows == 0 ? NotFound() : ServiceResult.Success();
    }

    // LINQ GroupBy (S9) → one SQL GROUP BY with COUNT.
    public Task<Dictionary<int, int>> GetVeterinarianCountsAsync() =>
        db.VeterinarianServiceOfferings
            .Where(o => o.Veterinarian.IsActive)
            .GroupBy(o => o.ServiceId)
            .Select(g => new { ServiceId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.ServiceId, x => x.Count);

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var service = await db.Services.FindAsync(id);
        if (service is null)
            return NotFound();

        if (await db.Appointments.AnyAsync(a => a.ServiceId == id))
            service.IsActive = false;       // history must survive (soft delete)
        else
            db.Services.Remove(service);    // the veterinarian–service links are deleted too (cascade)

        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    // The column is numeric(10,2): PostgreSQL would silently round 12.345 to 12.35 (D63).
    // Compares values, not text: 12.340 is accepted.
    private static bool HasTooManyDecimals(decimal price) => decimal.Round(price, 2) != price;

    // Same text as the browser message in the service form.
    private static ServiceResult TooManyDecimals() =>
        ServiceResult.Failure(ServiceErrorType.Validation, "En fazla iki ondalık basamak girilebilir.");

    private static ServiceResult NotFound() =>
        ServiceResult.Failure(ServiceErrorType.NotFound, "Hizmet bulunamadı.");
}
