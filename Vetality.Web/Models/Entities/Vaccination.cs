namespace Vetality.Web.Models.Entities;

// Vaccination record of a pet (F9). Entered by Veterinarian or Admin (D6).
public class Vaccination
{
    public int Id { get; set; }

    public int PetId { get; set; }

    public Pet Pet { get; set; } = null!;

    public string VaccineName { get; set; } = string.Empty;

    // Dates without time → PostgreSQL "date" (D29).
    public DateOnly AdministeredDate { get; set; }

    // Null when no further dose is planned.
    public DateOnly? NextDoseDate { get; set; }

    // Nullable: the vaccine may have been given at another clinic. Delete: Restrict (D40).
    public int? VeterinarianId { get; set; }

    public Veterinarian? Veterinarian { get; set; }

    public string? Notes { get; set; }
}
