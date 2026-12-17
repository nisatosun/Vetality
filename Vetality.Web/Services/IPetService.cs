using Vetality.Web.Models.Entities;

namespace Vetality.Web.Services;

// Pets of a member (F7, F8). Every method takes the owner's id first and only touches
// pets with OwnerId == ownerId (D4, S8). Another member's pet looks the same as a missing one (D14).
// The owner id comes from the signed-in user (controller), never from a form.
// Admin methods are separate (D66), added in Step 4.
public interface IPetService
{
    Task<List<Pet>> GetOwnedAsync(string ownerId);

    // null → not found or not this member's pet. Step 5 adds the vaccinations here (D65).
    Task<Pet?> GetOwnedByIdAsync(string ownerId, int id);

    // The one place that finds a pet by name (D26, D102), for the MCP tools. Only this member's pets; whole name,
    // case-insensitive in Turkish. Several matches → Validation (asks which one); none → NotFound + the member's own pets.
    Task<ServiceResult<Pet>> FindOwnedByNameAsync(string ownerId, string name);

    // Returns the new pet's id. photo: optional (D119); a refused photo → nothing is saved.
    Task<ServiceResult<int>> CreateAsync(string ownerId, Pet pet, IFormFile? photo = null);

    // The owner is never changed. photo: null → the current photo stays.
    Task<ServiceResult> UpdateAsync(string ownerId, int id, Pet updated, IFormFile? photo = null);

    // Refused (Conflict) if the pet has any appointment; vaccinations and the photo file are deleted with it (D20, D69).
    Task<ServiceResult> DeleteAsync(string ownerId, int id);

    // Photo (F8, D64): upload or replace. JPEG/PNG up to 2 MB, type decided by the file's first bytes.
    // IFormFile: only MVC uploads photos (not the API or MCP), so this ASP.NET type costs nothing here.
    Task<ServiceResult> SetPhotoAsync(string ownerId, int id, IFormFile? photo);

    // Succeeds also when there is no photo.
    Task<ServiceResult> RemovePhotoAsync(string ownerId, int id);

    // null → no such pet, another member's pet (D14), or no photo.
    Task<PetPhoto?> GetPhotoAsync(string ownerId, int id);

    // ---------- Admin only (D66): NO ownership check ----------
    // Callers: Areas/Admin controllers (behind the Admin role) and the Development demo seed
    // (DemoDataSeeder: trusted server code, no user input). Never called with a member's request data.
    // Kept separate on purpose: no member method ever runs without its ownerId filter (S8).

    // With Owner; ordered by owner name, then pet name.
    Task<List<Pet>> GetAllForAdminAsync();

    // With Owner; null → not found.
    Task<Pet?> GetByIdForAdminAsync(int id);

    // null → not found or no photo.
    Task<PetPhoto?> GetPhotoForAdminAsync(int id);

    // ---------- Veterinarian panel (D27, D76, D77) ----------
    // A veterinarian sees a pet only while they are active and has a Pending, Approved or Completed
    // appointment with it (D27, D80a). Otherwise the pet is "not found" (D14, S8): same for every method.
    // userId comes from the signed-in user (controller), never from a form.

    // With the vaccinations (D77); null → not visible to this veterinarian.
    Task<VeterinarianPetAccess?> GetByIdForVeterinarianAsync(string userId, int id);

    // null → not visible, or no photo.
    Task<PetPhoto?> GetPhotoForVeterinarianAsync(string userId, int id);

    // D27 + D76: only a record of this pet entered for this veterinarian; null otherwise (edit form).
    Task<Vaccination?> GetOwnVaccinationForVeterinarianAsync(string userId, int petId, int id);

    // The veterinarian (D76) and the pet always come from the signed-in user and the URL, never from the form.
    // The vaccination rules (D67) are IVaccinationService's, unchanged (D4).
    Task<ServiceResult> AddVaccinationByVeterinarianAsync(string userId, int petId, Vaccination vaccination);
    Task<ServiceResult> UpdateVaccinationByVeterinarianAsync(string userId, int petId, int id, Vaccination updated);
    Task<ServiceResult> DeleteVaccinationByVeterinarianAsync(string userId, int petId, int id);
}

// The pet a veterinarian may see + who is asking: VeterinarianId marks their own vaccinations (D76),
// VeterinarianName is shown on the vaccination form instead of a choice. OwnerName: name only, no e-mail (D84, D121).
public record VeterinarianPetAccess(Pet Pet, int VeterinarianId, string VeterinarianName, string OwnerName);

// A photo to send to the browser: full path on disk + MIME type (for PhysicalFile).
public record PetPhoto(string FilePath, string ContentType);
