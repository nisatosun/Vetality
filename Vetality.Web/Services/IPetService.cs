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

    // Returns the new pet's id.
    Task<ServiceResult<int>> CreateAsync(string ownerId, Pet pet);

    // The owner is never changed.
    Task<ServiceResult> UpdateAsync(string ownerId, int id, Pet updated);

    // Refused (Conflict) if the pet has any appointment; vaccinations are deleted with it (D20, D69).
    Task<ServiceResult> DeleteAsync(string ownerId, int id);
}
