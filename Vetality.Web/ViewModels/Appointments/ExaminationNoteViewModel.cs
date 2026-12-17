using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Vetality.Web.ViewModels.Appointments;

// Examination note form (F10, D75), used by the Veterinarian and Admin panels.
// Limits = column lengths (D60); the service checks them again after Trim.
public class ExaminationNoteViewModel
{
    [Display(Name = "Tanı")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(2000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string? Diagnosis { get; set; }

    [Display(Name = "Tedavi")]
    [StringLength(2000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string? Treatment { get; set; }

    [Display(Name = "Notlar")]
    [StringLength(2000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string? Notes { get; set; }

    // Summary above the form; display only, never read from the form.
    [BindNever] public int AppointmentId { get; set; }
    [BindNever] public string PetName { get; set; } = string.Empty;
    [BindNever] public string PetKind { get; set; } = string.Empty;
    [BindNever] public string ServiceName { get; set; } = string.Empty;
    [BindNever] public DateTime StartTime { get; set; }
    [BindNever] public bool IsNew { get; set; }
}
