namespace Vetality.Web.Models.Entities;

// M:N join: veterinarian ↔ specialty. Composite key (VeterinarianId, SpecialtyId) in Fluent API.
public class VeterinarianSpecialty
{
    public int VeterinarianId { get; set; }

    public Veterinarian Veterinarian { get; set; } = null!;

    public int SpecialtyId { get; set; }

    public Specialty Specialty { get; set; } = null!;
}
