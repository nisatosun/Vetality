using System.ComponentModel.DataAnnotations;

namespace Vetality.Web.ViewModels.Account;

// Login form.
public class LoginViewModel
{
    [Display(Name = "E-posta")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Şifre")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    // Checked → the cookie survives closing the browser (D118); unchecked → session cookie.
    [Display(Name = "Beni hatırla")]
    public bool RememberMe { get; set; }
}
