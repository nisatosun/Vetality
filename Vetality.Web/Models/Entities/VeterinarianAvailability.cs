namespace Vetality.Web.Models.Entities;

// Weekly recurring availability window. A veterinarian may have several windows
// on the same day (e.g. 09:00–12:00 and 14:00–18:00), so DayOfWeek is NOT unique (D39).
public class VeterinarianAvailability
{
    public int Id { get; set; }

    public int VeterinarianId { get; set; }

    public Veterinarian Veterinarian { get; set; } = null!;

    // Stored as int (D39).
    public DayOfWeek DayOfWeek { get; set; }

    // Clinic local time (D29). StartTime < EndTime is validated in the service layer.
    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }
}
