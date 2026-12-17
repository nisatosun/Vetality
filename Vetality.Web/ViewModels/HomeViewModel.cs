namespace Vetality.Web.ViewModels;

// Public home page (D112): active services, working hours and contact details from the database.
public class HomeViewModel
{
    public List<HomeService> Services { get; init; } = [];
    public List<HomeWorkingHour> WorkingHours { get; init; } = [];   // seven days, Monday first

    public required string ClinicName { get; init; }
    public required string Address { get; init; }
    public required string Phone { get; init; }
    public required string Email { get; init; }
    public string? Description { get; init; }
}

public record HomeService(string Name, string? Description, int DurationMinutes, decimal Price);

public record HomeWorkingHour(DayOfWeek Day, bool IsClosed, TimeOnly? OpenTime, TimeOnly? CloseTime);
