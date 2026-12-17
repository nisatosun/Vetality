namespace Vetality.Web.Models.Entities;

// Veterinarian profile, linked 1:1 to an Identity user (UserId is unique — Fluent API).
// First/last name, e-mail and phone (PhoneNumber) live on ApplicationUser; not duplicated here.
public class Veterinarian
{
    public int Id { get; set; }

    // FK → AspNetUsers.Id (IdentityUser uses string keys).
    public string UserId { get; set; } = string.Empty;

    // "= null!": EF fills this when loaded (Include); never null for a saved row.
    public ApplicationUser User { get; set; } = null!;

    public string Title { get; set; } = string.Empty;

    public string? Bio { get; set; }

    // Random file name of the profile photo (<guid>.jpg), as Pet.PhotoPath; null = no photo (D119).
    public string? PhotoPath { get; set; }

    // Soft delete: a referenced veterinarian is deactivated instead of deleted (D20).
    public bool IsActive { get; set; } = true;

    public ICollection<VeterinarianSpecialty> Specialties { get; set; } = new List<VeterinarianSpecialty>();

    public ICollection<VeterinarianServiceOffering> ServiceOfferings { get; set; } = new List<VeterinarianServiceOffering>();

    public ICollection<VeterinarianAvailability> Availabilities { get; set; } = new List<VeterinarianAvailability>();

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
