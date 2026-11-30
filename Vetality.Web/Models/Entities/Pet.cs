using Vetality.Web.Models.Enums;

namespace Vetality.Web.Models.Entities;

// A member's pet. Ownership (OwnerId == current user) is checked in the service layer (D4, S8).
public class Pet
{
    public int Id { get; set; }

    // FK → AspNetUsers.Id (the owner, role "Uye").
    public string OwnerId { get; set; } = string.Empty;

    public ApplicationUser Owner { get; set; } = null!;

    public string Name { get; set; } = string.Empty;

    public Species Species { get; set; }

    // Optional: mixed breed / unknown, and not meaningful for every species (e.g. reptiles).
    public string? Breed { get; set; }

    // Date without time → PostgreSQL "date" (D29).
    public DateOnly BirthDate { get; set; }

    public decimal WeightKg { get; set; }

    // Relative path under wwwroot/uploads with a random file name (D9); null when no photo.
    public string? PhotoPath { get; set; }

    // Deleted together with the pet (cascade, D20).
    public ICollection<Vaccination> Vaccinations { get; set; } = new List<Vaccination>();

    // A pet with appointments cannot be deleted (Restrict, D20).
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
