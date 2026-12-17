using Vetality.Web.Models.Entities;
using Vetality.Web.Models.Enums;
using Vetality.Web.Services;
using Vetality.Web.ViewModels.Pets;

namespace Vetality.Web.ViewModels.Appointments;

// Who is looking at the appointment: decides what is shown (D84), not whether a field happens to be empty.
public enum AppointmentViewer
{
    Member,         // own appointment: no owner or audit rows
    Admin,          // owner name + e-mail, audit times
    Veterinarian    // owner name only (least information, D84), audit times
}

// List row and details page (F13). Shared by the member, Admin (Step 3) and Veterinarian (Step 4)
// screens, so the mapping lives here (D70). Display only: never bound from a form.
public class AppointmentViewModel
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string PetKind { get; set; } = string.Empty;   // "Kedi · Tekir"
    public string SpeciesName { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public string VeterinarianName { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public int DurationMinutes { get; set; }   // snapshot (D10)
    public decimal Price { get; set; }         // snapshot (D10)
    public AppointmentStatus Status { get; set; }
    public string? OwnerNote { get; set; }
    public string? RejectionReason { get; set; }   // shown to the member when rejected (D23)

    // What the page shows, set by FromEntity from the viewer (D84).
    public bool ShowOwner { get; set; }
    public bool ShowOwnerContact { get; set; }
    public bool ShowAuditTimes { get; set; }

    // Filled only when shown: the Veterinarian's model never carries the e-mail (D84).
    public string? OwnerName { get; set; }
    public string? OwnerEmail { get; set; }

    // Audit times, already converted to clinic time for display (D29).
    public DateTime? CreatedAt { get; set; }
    public DateTime? DecidedAt { get; set; }

    // Examination note (F10): filled in Step 5; null until then.
    public string? Diagnosis { get; set; }
    public string? Treatment { get; set; }
    public string? ExaminationNotes { get; set; }

    // Which buttons to show; decided by AppointmentService (the rule is in one place).
    public bool CanEdit { get; set; }
    public bool CanCancel { get; set; }
    public bool CanApprove { get; set; }
    public bool CanReject { get; set; }
    public bool CanComplete { get; set; }
    public bool CanWriteNote { get; set; }   // Veterinarian/Admin, Completed only (F10)

    // Needs Pet, Service, Veterinarian.User (and ExaminationNote when loaded);
    // Pet.Owner for the Admin and Veterinarian viewers.
    public static AppointmentViewModel FromEntity(Appointment a, AppointmentViewer viewer)
    {
        var showOwner = viewer is AppointmentViewer.Admin or AppointmentViewer.Veterinarian;
        var showOwnerContact = viewer is AppointmentViewer.Admin;
        var showAuditTimes = viewer is AppointmentViewer.Admin or AppointmentViewer.Veterinarian;

        return new AppointmentViewModel
        {
            Id = a.Id,
            PetId = a.PetId,
            PetName = a.Pet.Name,
            PetKind = PetViewModel.KindOf(a.Pet),
            SpeciesName = a.Pet.Species.GetDisplayName(),
            ServiceName = a.Service.Name,
            VeterinarianName = ViewModels.VeterinarianName.Short(a.Veterinarian),
            StartTime = a.StartTime,
            EndTime = a.EndTime,
            DurationMinutes = a.DurationMinutes,
            Price = a.Price,
            Status = a.Status,
            OwnerNote = a.OwnerNote,
            RejectionReason = a.RejectionReason,
            ShowOwner = showOwner,
            ShowOwnerContact = showOwnerContact,
            ShowAuditTimes = showAuditTimes,
            OwnerName = showOwner ? $"{a.Pet.Owner.FirstName} {a.Pet.Owner.LastName}" : null,
            OwnerEmail = showOwnerContact ? a.Pet.Owner.Email : null,
            CreatedAt = showAuditTimes ? ClinicClock.ToClinicTime(a.CreatedAt) : null,
            DecidedAt = showAuditTimes && a.DecidedAt is { } decidedAt ? ClinicClock.ToClinicTime(decidedAt) : null,
            Diagnosis = a.ExaminationNote?.Diagnosis,
            Treatment = a.ExaminationNote?.Treatment,
            ExaminationNotes = a.ExaminationNote?.Notes
        };
    }
}
