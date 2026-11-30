namespace Vetality.Web.Models.Entities;

// One row per weekday (DayOfWeek is unique, D38). Application code relies on DayOfWeek, not on Id.
public class ClinicWorkingHour
{
    public int Id { get; set; }

    // System.DayOfWeek, stored as int (exception to D32, see D39).
    public DayOfWeek DayOfWeek { get; set; }

    // Null when IsClosed = true; both filled and OpenTime < CloseTime when open (CHECK in Fluent API).
    public TimeOnly? OpenTime { get; set; }

    public TimeOnly? CloseTime { get; set; }

    public bool IsClosed { get; set; }
}
