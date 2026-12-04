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

        // Past appointments are not affected: they keep their own duration and price (D10).
        service.Name = updated.Name.Trim();
        service.Description = updated.Description?.Trim();
        service.DurationMinutes = updated.DurationMinutes;
        service.Price = updated.Price;
        service.IsActive = updated.IsActive;

        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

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

    private static ServiceResult NotFound() =>
        ServiceResult.Failure(ServiceErrorType.NotFound, "Hizmet bulunamadı.");
}
