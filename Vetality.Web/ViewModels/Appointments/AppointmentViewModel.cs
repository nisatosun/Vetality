using Vetality.Web.Models.Entities;
using Vetality.Web.Models.Enums;

namespace Vetality.Web.ViewModels.Appointments;

// List row and details page (F13). Shared by the member, Admin (Step 3) and Veterinarian (Step 4)
// screens, so the mapping lives here (D70). Display only: never bound from a form.
public class AppointmentViewModel
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public string VeterinarianName { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public int DurationMinutes { get; set; }   // snapshot (D10)
    public decimal Price { get; set; }         // snapshot (D10)
    public AppointmentStatus Status { get; set; }
    public string? OwnerNote { get; set; }
    public string? RejectionReason { get; set; }   // shown to the member when rejected (D23)

    // Examination note (F10): filled in Step 5; null until then.
    public string? Diagnosis { get; set; }
    public string? Treatment { get; set; }
    public string? ExaminationNotes { get; set; }

    // Which buttons to show; decided by AppointmentService (the rule is in one place).
    public bool CanEdit { get; set; }
    public bool CanCancel { get; set; }

    // Needs Pet, Service, Veterinarian.User (and ExaminationNote when loaded).
    public static AppointmentViewModel FromEntity(Appointment a) => new()
    {
        Id = a.Id,
        PetId = a.PetId,
        PetName = a.Pet.Name,
        ServiceName = a.Service.Name,
        VeterinarianName = $"{a.Veterinarian.User.FirstName} {a.Veterinarian.User.LastName}",
        StartTime = a.StartTime,
        EndTime = a.EndTime,
        DurationMinutes = a.DurationMinutes,
        Price = a.Price,
        Status = a.Status,
        OwnerNote = a.OwnerNote,
        RejectionReason = a.RejectionReason,
        Diagnosis = a.ExaminationNote?.Diagnosis,
        Treatment = a.ExaminationNote?.Treatment,
        ExaminationNotes = a.ExaminationNote?.Notes
    };
}
