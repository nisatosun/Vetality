using Vetality.Web.Models.Entities;

namespace Vetality.Web.Services;

// Veterinarian specialties (F4): seeded list + simple admin CRUD (D22).
public interface ISpecialtyService
{
    Task<List<Specialty>> GetAllAsync();

    // null → not found.
    Task<Specialty?> GetByIdAsync(int id);

    Task<ServiceResult> CreateAsync(string name);

    Task<ServiceResult> UpdateAsync(int id, string name);

    Task<ServiceResult> DeleteAsync(int id);
}
