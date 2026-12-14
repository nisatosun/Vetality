using Vetality.Web.Models.Entities;

namespace Vetality.Web.DTOs;

// A bookable clinic service (F2) as the API returns it (F17: never the entity itself).
public record ServiceDto(int Id, string Name, string? Description, int DurationMinutes, decimal Price)
{
    public static ServiceDto FromEntity(Service s) => new(s.Id, s.Name, s.Description, s.DurationMinutes, s.Price);
}
