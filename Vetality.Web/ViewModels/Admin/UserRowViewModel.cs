using Vetality.Web.Authorization;
using Vetality.Web.Services;

namespace Vetality.Web.ViewModels.Admin;

// One row of the Admin user list (D122).
public record UserRowViewModel(string FullName, string Email, DateTime CreatedAt, string RelatedRecord, string RoleName, string RoleCss)
{
    public static UserRowViewModel FromSummary(UserSummary u)
    {
        var (related, role, css) = u.Role switch
        {
            Roles.Admin => ("Sistem Yöneticisi", "Admin", "role-admin"),
            Roles.Veteriner => (u.VeterinarianId is { } id ? $"Veteriner Profili (#{id})" : "—", "Veteriner", "role-vet"),
            _ => ($"{u.PetCount} Evcil Hayvan", "Üye", "role-member")
        };
        return new(u.FullName, u.Email, ClinicClock.ToClinicTime(u.CreatedAt), related, role, css);
    }
}
