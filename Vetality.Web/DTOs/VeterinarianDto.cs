using Vetality.Web.Models.Entities;

namespace Vetality.Web.DTOs;

// A veterinarian in the API list (F16, D86): no e-mail or phone (least information, D84).
public record VeterinarianDto(
    int Id, string FirstName, string LastName, string Title,
    IReadOnlyList<string> Specialties, IReadOnlyList<string> Services)
{
    // Needs User, Specialties.Specialty and ServiceOfferings.Service loaded
    // (VeterinarianService.GetActiveAsync loads only the active services).
    public static VeterinarianDto FromEntity(Veterinarian v) => new(
        v.Id, v.User.FirstName, v.User.LastName, v.Title,
        v.Specialties.Select(s => s.Specialty.Name).Order().ToList(),
        v.ServiceOfferings.Select(o => o.Service.Name).Order().ToList());
}
