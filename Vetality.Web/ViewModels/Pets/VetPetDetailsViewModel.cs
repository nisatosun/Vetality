using Vetality.Web.ViewModels.Appointments;

namespace Vetality.Web.ViewModels.Pets;

// Veterinarian's pet page (D27, D77): pet details and vaccinations, plus the pet's appointments
// with THIS veterinarian only, with their examination notes. No owner details (D84).
public class VetPetDetailsViewModel
{
    public required PetViewModel Pet { get; init; }

    public List<AppointmentViewModel> Appointments { get; init; } = [];
}
