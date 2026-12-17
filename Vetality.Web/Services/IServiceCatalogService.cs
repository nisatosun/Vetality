using Vetality.Web.Models.Entities;

namespace Vetality.Web.Services;

// Clinic services with duration and price (F2). Name: see D41.
public interface IServiceCatalogService
{
    // Active and inactive services.
    Task<List<Service>> GetAllAsync();

    // null → not found.
    Task<Service?> GetByIdAsync(int id);

    Task<ServiceResult> CreateAsync(Service service);

    Task<ServiceResult> UpdateAsync(int id, Service updated);

    // "Pasife Al" / "Aktifleştir" on the list (D119): only the flag changes.
    Task<ServiceResult> SetActiveAsync(int id, bool isActive);

    // Service id → number of ACTIVE veterinarians who offer it; a service nobody offers is not in the result.
    Task<Dictionary<int, int>> GetVeterinarianCountsAsync();

    // Deactivates the service if it has appointments, otherwise deletes it (D20, D56).
    Task<ServiceResult> DeleteAsync(int id);
}
