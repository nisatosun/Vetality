using Microsoft.AspNetCore.Identity;

namespace Vetality.Web.Models.Entities;

// Identity user extended with profile fields.
// Id, Email, UserName, PasswordHash, PhoneNumber ... come from IdentityUser (not redefined here).
public class ApplicationUser : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    // Audit field: always UTC → timestamptz (D29).
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
