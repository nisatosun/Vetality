using Vetality.Web.Models.Enums;

namespace Vetality.Web.Models.Entities;

// An appointment for a pet with a veterinarian for a service.
// No OwnerId here: the owner is Pet.OwnerId (single source of truth).
public class Appointment
{
    public int Id { get; set; }

    public int PetId { get; set; }

    public Pet Pet { get; set; } = null!;

    public int VeterinarianId { get; set; }

    public Veterinarian Veterinarian { get; set; } = null!;

    public int ServiceId { get; set; }

    public Service Service { get; set; } = null!;

    // Clinic local time, Kind = Unspecified → "timestamp without time zone" (D29).
    public DateTime StartTime { get; set; }

    // StartTime + DurationMinutes, computed in the service layer.
    public DateTime EndTime { get; set; }

    // Snapshots of the service at booking time (D10): later price/duration changes
    // do not alter past appointments or the revenue report.
    public int DurationMinutes { get; set; }

    public decimal Price { get; set; }

    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

    public string? OwnerNote { get; set; }

    // Required when rejecting — enforced in the service layer (D23), not in the database.
    public string? RejectionReason { get; set; }

    // Audit fields, UTC → timestamptz (D29).
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Set when the appointment is approved/rejected; null while pending.
    public DateTime? DecidedAt { get; set; }

    // 1:1, only for completed appointments (F10). Deleted with the appointment (cascade, D20).
    public ExaminationNote? ExaminationNote { get; set; }
}
