using System.ComponentModel.DataAnnotations;

namespace Vetality.Web.ViewModels.Admin;

// Clinic information + seven weekdays in one form (F1). Lengths = database columns (D60).
public class ClinicEditViewModel
{
    [Display(Name = "Klinik adı")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Adres")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(250, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Address { get; set; } = string.Empty;

    [Display(Name = "Telefon")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(20, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Phone { get; set; } = string.Empty;

    [Display(Name = "E-posta")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [StringLength(256, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Açıklama")]
    [StringLength(1000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string? Description { get; set; }

    public List<WorkingHourViewModel> WorkingHours { get; set; } = [];
}

// One weekday row. The closed/open rule spans several fields, so it is checked in ClinicService.
public class WorkingHourViewModel
{
    public DayOfWeek DayOfWeek { get; set; }

    [Display(Name = "Kapalı")]
    public bool IsClosed { get; set; }

    [Display(Name = "Açılış")]
    public TimeOnly? OpenTime { get; set; }

    [Display(Name = "Kapanış")]
    public TimeOnly? CloseTime { get; set; }
}
