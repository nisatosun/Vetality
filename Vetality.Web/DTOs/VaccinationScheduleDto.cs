using Vetality.Web.Models.Entities;
using Vetality.Web.Services;

namespace Vetality.Web.DTOs;

// One vaccination record (F9) as the API returns it.
public record VaccinationDto(
    int Id, string VaccineName, DateOnly AdministeredDate, DateOnly? NextDoseDate, string? VeterinarianName, string? Notes)
{
    // Veterinarian.User is loaded by PetService's details queries; null = not given / another clinic (D40).
    public static VaccinationDto FromEntity(Vaccination v) => new(
        v.Id, v.VaccineName, v.AdministeredDate, v.NextDoseDate,
        v.Veterinarian?.User is { } user ? $"{user.FirstName} {user.LastName}" : null,
        v.Notes);
}

// A pet's vaccination history and upcoming doses (F16, D94).
public record VaccinationScheduleDto(
    int PetId, string PetName, IReadOnlyList<VaccinationDto> History, IReadOnlyList<VaccinationDto> Upcoming)
{
    public static VaccinationScheduleDto FromSchedule(Pet pet, VaccinationSchedule schedule) => new(
        pet.Id, pet.Name,
        schedule.History.Select(VaccinationDto.FromEntity).ToList(),
        schedule.Upcoming.Select(VaccinationDto.FromEntity).ToList());
}
