using Vetality.Web.Models.Entities;

namespace Vetality.Web.Services;

// Veterinarian business rules (F3). A veterinarian = Identity user + Veterinarian profile;
// names, e-mail and phone are on Veterinarian.User.
// Create/Update also save the assigned specialties (F4) and services (F5).
public interface IVeterinarianService
{
    // Active and inactive veterinarians, with User.
    Task<List<Veterinarian>> GetAllAsync();

    // REST API list (F16, D86): ACTIVE veterinarians only (D80), with User, specialties and their ACTIVE services.
    // Both filters are optional (null = no filter); serviceId matches only an active service, as in booking.
    Task<List<Veterinarian>> GetActiveAsync(int? specialtyId, int? serviceId);

    // With User, specialties, services and availability; null → not found.
    Task<Veterinarian?> GetByIdAsync(int id);

    // User + Veteriner role + profile, all or nothing (D21).
    Task<ServiceResult> CreateAsync(Veterinarian veterinarian, string password);

    // The password is not changed here (D57).
    Task<ServiceResult> UpdateAsync(int id, Veterinarian updated);

    // Deactivates if there are appointments or vaccinations, otherwise deletes profile + user (D56).
    Task<ServiceResult> DeleteAsync(int id);

    // Weekly availability (F6): add and delete only, no update (D58).
    Task<ServiceResult> AddAvailabilityAsync(VeterinarianAvailability availability);

    Task<ServiceResult> DeleteAvailabilityAsync(int veterinarianId, int availabilityId);
}
