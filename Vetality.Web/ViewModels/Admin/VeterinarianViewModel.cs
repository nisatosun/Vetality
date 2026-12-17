using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Vetality.Web.ViewModels.Admin;

// List row, details and edit form (F3). Limits: D60.
public class VeterinarianViewModel
{
    public int Id { get; set; }

    [Display(Name = "Ad")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string FirstName { get; set; } = string.Empty;

    [Display(Name = "Soyad")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string LastName { get; set; } = string.Empty;

    [Display(Name = "E-posta")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [StringLength(256, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Telefon")]
    [StringLength(20, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string? PhoneNumber { get; set; }

    [Display(Name = "Unvan")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Title { get; set; } = string.Empty;

    [Display(Name = "Biyografi")]
    [StringLength(1000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string? Bio { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

    // Ids of the checked boxes (F4); nothing checked → empty list. Services have their own page (F5, D119).
    public List<int> SpecialtyIds { get; set; } = [];

    // Display only: profile photo file name (cache version, as PetViewModel.PhotoPath), short name, number of active services.
    [BindNever]
    public string? PhotoPath { get; set; }

    [BindNever]
    public string ShortName { get; set; } = string.Empty;

    [BindNever]
    public int ServiceCount { get; set; }

    // Names shown on the details page.
    public List<string> SpecialtyNames { get; set; } = [];

    public List<string> ServiceNames { get; set; } = [];

    public List<AvailabilityViewModel> Availabilities { get; set; } = [];
}

// Weekly availability window (F6): row on the details page and the add form.
// "TimeOnly?" + Required: an empty field gives a message instead of becoming 00:00.
public class AvailabilityViewModel
{
    public int Id { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek DayOfWeek { get; set; } = DayOfWeek.Monday;

    [Display(Name = "Başlangıç")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    public TimeOnly? StartTime { get; set; }

    [Display(Name = "Bitiş")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    public TimeOnly? EndTime { get; set; }
}

// Create form = the same fields + first password (D21). Same password rules as members (D45).
public class VeterinarianCreateViewModel : VeterinarianViewModel
{
    [Display(Name = "İlk şifre")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "{0} en az {2}, en fazla {1} karakter olmalıdır.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;
}
