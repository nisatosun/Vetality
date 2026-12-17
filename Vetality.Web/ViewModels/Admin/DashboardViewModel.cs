using Vetality.Web.ViewModels.Appointments;

namespace Vetality.Web.ViewModels.Admin;

// Admin summary page (D108, D110). Every number is the length of a list returned by an existing service method.
public class DashboardViewModel
{
    public int ActiveVeterinarians { get; init; }
    public int PendingAppointments { get; init; }
    public int ActiveServices { get; init; }
    public int Pets { get; init; }

    // The first few pending appointments, earliest start first.
    public List<AppointmentViewModel> Pending { get; init; } = [];
}
