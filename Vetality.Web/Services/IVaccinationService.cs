using Vetality.Web.Models.Entities;

namespace Vetality.Web.Services;

// Vaccination records of a pet (F9). NO ownership or role check here: the caller authorizes.
// Callers: the Admin controller (D65); in Session 06 also the Veterinarian panel, after its D27 access check.
// Members read vaccinations only through PetService's ownership-checked details (D4, D65).
// No "ForAdmin" suffix: unlike PetService, this class has no ownership-checked methods to tell apart.
// Every method takes the petId and only touches a record of that pet (else NotFound).
public interface IVaccinationService
{
    // null → no such record for this pet.
    Task<Vaccination?> GetByIdAsync(int petId, int id);

    Task<ServiceResult> CreateAsync(int petId, Vaccination vaccination);

    Task<ServiceResult> UpdateAsync(int petId, int id, Vaccination updated);

    Task<ServiceResult> DeleteAsync(int petId, int id);
}
