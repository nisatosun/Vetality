using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Vetality.Web.ViewModels.Appointments;

// The veterinarian's own weekly working hours (D121). One row per window: a day with two windows
// (09-12 and 13-17) has two rows; a day off has one unchecked row.
public class WorkingWeekViewModel
{
    public List<WorkingDayRow> Days { get; set; } = [];

    // Right-hand card, assigned by the Admin; display only.
    [BindNever] public List<string> Specialties { get; set; } = [];
    [BindNever] public List<WorkingWeekService> Services { get; set; } = [];
}

public class WorkingDayRow
{
    public DayOfWeek DayOfWeek { get; set; }
    public bool IsWorking { get; set; }

    // Empty on a day off: the browser does not send disabled inputs.
    public TimeOnly? StartTime { get; set; }
    public TimeOnly? EndTime { get; set; }
}

public record WorkingWeekService(string Name, int DurationMinutes);
