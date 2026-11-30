namespace Vetality.Web.Models.Entities;

// M:N join: services a veterinarian can provide (F5). Name chosen to avoid clashing
// with the VeterinarianService business class (D41). Composite key in Fluent API.
public class VeterinarianServiceOffering
{
    public int VeterinarianId { get; set; }

    public Veterinarian Veterinarian { get; set; } = null!;

    public int ServiceId { get; set; }

    public Service Service { get; set; } = null!;
}
