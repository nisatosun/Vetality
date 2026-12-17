using Vetality.Web.Models.Entities;

namespace Vetality.Web.Services;

// Veterinarian business rules (F3). A veterinarian = Identity user + Veterinarian profile;
// names, e-mail and phone are on Veterinarian.User.
// Create/Update also save the assigned specialties (F4); services (F5) have their own method (D119).
public interface IVeterinarianService
{
    // Active and inactive veterinarians, with User, specialties and services.
    Task<List<Veterinarian>> GetAllAsync();

    // REST API list (F16, D86): ACTIVE veterinarians only (D80), with User, specialties and their ACTIVE services.
    // Both filters are optional (null = no filter); serviceId matches only an active service, as in booking.
    Task<List<Veterinarian>> GetActiveAsync(int? specialtyId, int? serviceId);

    // With User, specialties, services and availability; null → not found.
    Task<Veterinarian?> GetByIdAsync(int id);

    // User + Veteriner role + profile, all or nothing (D21). photo: optional (D119), same rules as pet photos.
    Task<ServiceResult> CreateAsync(Veterinarian veterinarian, string password, IFormFile? photo = null);

    // The password is not changed here (D57), nor the services. photo: null → the current photo stays.
    Task<ServiceResult> UpdateAsync(int id, Veterinarian updated, IFormFile? photo = null);

    // The services this veterinarian offers (F5): exactly the given active ones; inactive ones stay as they are (D61).
    Task<ServiceResult> UpdateServicesAsync(int id, List<int> serviceIds);

    // null → not found or no photo.
    Task<PetPhoto?> GetPhotoAsync(int id);

    // Deactivates if there are appointments or vaccinations, otherwise deletes profile + user (D56).
    Task<ServiceResult> DeleteAsync(int id);

    // Weekly availability (F6): add and delete only, no update (D58).
    Task<ServiceResult> AddAvailabilityAsync(VeterinarianAvailability availability);

    Task<ServiceResult> DeleteAvailabilityAsync(int veterinarianId, int availabilityId);

    // ---------- the veterinarian's own panel (D121): userId comes from the signed-in user (S8) ----------

    // Same data as GetByIdAsync; null → no profile or inactive (D80a).
    Task<Veterinarian?> GetOwnAsync(string userId);

    // Replaces the own weekly availability with the given windows (rules: D58). Existing appointments do not change.
    Task<ServiceResult> SaveOwnWeekAsync(string userId, List<VeterinarianAvailability> week);
}
