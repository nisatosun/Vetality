using Vetality.Web.Models.Entities;

namespace Vetality.Web.Services;

// Account business rules. Login / logout are not here: they only create or delete the
// authentication cookie, which is the controller's (HTTP layer's) job.
public interface IAccountService
{
    // Self-registration always creates a member (Uye) — never Admin or Veteriner (S5, F7).
    // Returns the created user so the controller can sign them in.
    Task<ServiceResult<ApplicationUser>> RegisterMemberAsync(
        string firstName, string lastName, string email, string password);

    // Admin only (D122): every account with its role, newest last. Read-only: roles are not changed in the application.
    Task<List<UserSummary>> GetUsersAsync();
}

// One row of the Admin user list. VeterinarianId: the linked veterinarian profile, if any.
public record UserSummary(string FullName, string Email, DateTime CreatedAt, string? Role, int PetCount, int? VeterinarianId);
