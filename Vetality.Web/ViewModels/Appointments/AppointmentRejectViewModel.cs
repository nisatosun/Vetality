using System.ComponentModel.DataAnnotations;

namespace Vetality.Web.ViewModels.Appointments;

// Reject form (D23): the reason is required. Same limits in the service (Trim, ≤ 500 = column, D60).
// Used by the Admin panel now and the Veterinarian panel in Step 4 (_RejectForm partial).
public class AppointmentRejectViewModel
{
    [Display(Name = "Red nedeni")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string? Reason { get; set; }
}
