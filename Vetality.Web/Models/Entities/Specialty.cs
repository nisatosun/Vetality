namespace Vetality.Web.Models.Entities;

// Veterinarian specialty label (small animals, surgery, dermatology ...). Hard delete (D20).
public class Specialty
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;
}
