using System.ComponentModel.DataAnnotations;

namespace Vetality.Web.ViewModels.Account;

// Register form (S5). A ViewModel instead of ApplicationUser: only these five fields can be
// posted, so a user cannot send e.g. EmailConfirmed or a role (overposting protection).
// These attributes run on the server AND, through jQuery Validation Unobtrusive, in the browser (S3).
public class RegisterViewModel
{
    [Display(Name = "Ad")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]   // DB column: 50
    public string FirstName { get; set; } = string.Empty;

    [Display(Name = "Soyad")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]   // DB column: 50
    public string LastName { get; set; } = string.Empty;

    [Display(Name = "E-posta")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [StringLength(256, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]  // Identity column: 256
    public string Email { get; set; } = string.Empty;

    // Only the length is checked in the browser; complexity rules (upper/lower/digit/special)
    // are checked only on the server by Identity (D45) — the rule is written in one place.
    [Display(Name = "Şifre")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "{0} en az {2}, en fazla {1} karakter olmalıdır.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Şifre (tekrar)")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [Compare(nameof(Password), ErrorMessage = "Şifreler eşleşmiyor.")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = string.Empty;
}
