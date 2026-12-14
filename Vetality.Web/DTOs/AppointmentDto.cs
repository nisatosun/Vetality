using System.Text.Json.Serialization;
using Vetality.Web.Models.Entities;
using Vetality.Web.Models.Enums;
using Vetality.Web.ViewModels.Appointments;

namespace Vetality.Web.DTOs;

public record ExaminationNoteDto(string Diagnosis, string? Treatment, string? Notes);

// An appointment (F13) as the API returns it: list rows, details, POST and PATCH answers.
// Owner fields depend on WHO asks (D84), decided by the viewer, never by whether a value is empty:
// Member → neither (own appointment), Veterinarian → name only, Admin → name + e-mail.
// When not shown they are left out of the JSON entirely (WhenWritingNull).
public record AppointmentDto(
    int Id,
    int PetId,
    string PetName,
    string ServiceName,
    string VeterinarianName,
    DateTime StartTime,   // clinic local time, no offset (D90)
    DateTime EndTime,
    int DurationMinutes,  // snapshot (D10)
    decimal Price,        // snapshot (D10)
    AppointmentStatus Status,
    string? OwnerNote,
    string? RejectionReason,
    ExaminationNoteDto? ExaminationNote,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? OwnerName,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? OwnerEmail)
{
    // Needs Pet, Service, Veterinarian.User, ExaminationNote; Pet.Owner for the Admin and Veterinarian viewers
    // (the same loading as AppointmentViewModel.FromEntity).
    public static AppointmentDto FromEntity(Appointment a, AppointmentViewer viewer)
    {
        var showOwner = viewer is AppointmentViewer.Admin or AppointmentViewer.Veterinarian;
        var showOwnerEmail = viewer is AppointmentViewer.Admin;

        return new AppointmentDto(
            a.Id, a.PetId, a.Pet.Name, a.Service.Name,
            $"{a.Veterinarian.User.FirstName} {a.Veterinarian.User.LastName}",
            a.StartTime, a.EndTime, a.DurationMinutes, a.Price, a.Status,
            a.OwnerNote, a.RejectionReason,
            a.ExaminationNote is { } n ? new ExaminationNoteDto(n.Diagnosis, n.Treatment, n.Notes) : null,
            showOwner ? $"{a.Pet.Owner.FirstName} {a.Pet.Owner.LastName}" : null,
            showOwnerEmail ? a.Pet.Owner.Email : null);
    }
}
