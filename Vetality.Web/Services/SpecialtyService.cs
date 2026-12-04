using Microsoft.EntityFrameworkCore;
using Vetality.Web.Data;
using Vetality.Web.Models.Entities;

namespace Vetality.Web.Services;

public class SpecialtyService(AppDbContext db) : ISpecialtyService
{
    public Task<List<Specialty>> GetAllAsync() =>
        db.Specialties.AsNoTracking().OrderBy(s => s.Name).ToListAsync();

    public Task<Specialty?> GetByIdAsync(int id) =>
        db.Specialties.AsNoTracking().SingleOrDefaultAsync(s => s.Id == id);

    public async Task<ServiceResult> CreateAsync(string name)
    {
        name = name.Trim();   // "Cerrahi " and "Cerrahi" are the same specialty (D60)

        if (await db.Specialties.AnyAsync(s => s.Name == name))
            return DuplicateName();

        db.Specialties.Add(new Specialty { Name = name });
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> UpdateAsync(int id, string name)
    {
        var specialty = await db.Specialties.FindAsync(id);
        if (specialty is null)
            return NotFound();

        name = name.Trim();

        // Other rows only: saving without changing the name is allowed.
        if (await db.Specialties.AnyAsync(s => s.Name == name && s.Id != id))
            return DuplicateName();

        specialty.Name = name;
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    // Hard delete (D20): a specialty is only a label. The database also removes the
    // VeterinarianSpecialty rows (cascade); the veterinarians themselves stay.
    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var deletedRows = await db.Specialties.Where(s => s.Id == id).ExecuteDeleteAsync();
        return deletedRows == 0 ? NotFound() : ServiceResult.Success();
    }

    // The unique index would reject it anyway; checked first to give an understandable message (D60).
    private static ServiceResult DuplicateName() =>
        ServiceResult.Failure(ServiceErrorType.Conflict, "Bu uzmanlık alanı zaten kayıtlı.");

    private static ServiceResult NotFound() =>
        ServiceResult.Failure(ServiceErrorType.NotFound, "Uzmanlık alanı bulunamadı.");
}
