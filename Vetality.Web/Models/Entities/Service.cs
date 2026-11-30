namespace Vetality.Web.Models.Entities;

// A clinic service (examination, vaccination, grooming ...) with duration and price.
public class Service
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int DurationMinutes { get; set; }

    public decimal Price { get; set; }

    // Soft delete: a referenced service is deactivated instead of deleted (D20).
    public bool IsActive { get; set; } = true;
}
