using System.ComponentModel.DataAnnotations;
using Vetality.Web.Models.Enums;

namespace Vetality.Web.DTOs;

// Body of PATCH /api/appointments/{id}/status (D96). Status as text ("Approved") or number;
// an undefined number (99) reaches the service, which answers "Geçersiz durum." (400).
public class ChangeStatusRequest
{
    [Required(ErrorMessage = "Durum (status) zorunludur.")]
    public AppointmentStatus? Status { get; init; }

    // Required only for Rejected — checked in the service (D23).
    [StringLength(500, ErrorMessage = "Red nedeni en fazla 500 karakter olabilir.")]
    public string? RejectionReason { get; init; }
}
