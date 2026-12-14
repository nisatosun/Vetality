using Vetality.Web.Services;

namespace Vetality.Web.DTOs;

// A veterinarian with free start times on the requested day (F16 "uygun hekimler", D93).
// Slots are clinic local times without offset (D90), e.g. "2026-12-16T09:00:00".
public record AvailableVeterinarianDto(
    int VeterinarianId, string FirstName, string LastName, string Title, IReadOnlyList<DateTime> Slots)
{
    // Needs Veterinarian.User loaded.
    public static AvailableVeterinarianDto FromResult(VeterinarianSlots v) => new(
        v.Veterinarian.Id, v.Veterinarian.User.FirstName, v.Veterinarian.User.LastName,
        v.Veterinarian.Title, v.Slots);
}
