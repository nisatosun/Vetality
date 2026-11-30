namespace Vetality.Web.Models.Entities;

// Single-row table (single clinic, D5). Id is always 1; enforced in Fluent API (D38).
public class ClinicInfo
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string? Description { get; set; }
}
