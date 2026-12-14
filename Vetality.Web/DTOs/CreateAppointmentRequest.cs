using System.ComponentModel.DataAnnotations;

namespace Vetality.Web.DTOs;

// Body of POST /api/appointments: only the fields a member may choose (no entity → no overposting).
// Nullable + [Required]: a missing field is a Turkish 400, not a silent 0 (S3).
public class CreateAppointmentRequest
{
    [Required(ErrorMessage = "Hayvan (petId) zorunludur.")]
    public int? PetId { get; init; }

    [Required(ErrorMessage = "Hizmet (serviceId) zorunludur.")]
    public int? ServiceId { get; init; }

    [Required(ErrorMessage = "Hekim (veterinarianId) zorunludur.")]
    public int? VeterinarianId { get; init; }

    // Clinic local time without offset, e.g. "2026-12-21T10:00" (D90); "Z" or an offset → 400 in the service.
    [Required(ErrorMessage = "Başlangıç saati (startTime) zorunludur.")]
    public DateTime? StartTime { get; init; }

    [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")]
    public string? OwnerNote { get; init; }
}
