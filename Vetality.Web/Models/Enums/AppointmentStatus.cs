namespace Vetality.Web.Models.Enums;

// Appointment lifecycle (D7, transitions in D23). Stored as string in the database (D32).
// Turkish display names (Bekliyor, Onaylandı ...) are added in the UI sessions.
public enum AppointmentStatus
{
    Pending,
    Approved,
    Rejected,
    Completed,
    Cancelled
}
