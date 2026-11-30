namespace Vetality.Web.Models.Entities;

// Examination note entered by the veterinarian for a completed appointment (F10).
// 1:1 with Appointment: AppointmentId has a unique index (Fluent API).
public class ExaminationNote
{
    public int Id { get; set; }

    public int AppointmentId { get; set; }

    public Appointment Appointment { get; set; } = null!;

    public string Diagnosis { get; set; } = string.Empty;

    public string? Treatment { get; set; }

    public string? Notes { get; set; }

    // Audit field, UTC → timestamptz (D29).
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
