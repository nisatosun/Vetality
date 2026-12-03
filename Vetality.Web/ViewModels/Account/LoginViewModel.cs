using System.ComponentModel.DataAnnotations;

namespace Vetality.Web.ViewModels.Account;

// Login form. No "remember me": the cookie is always a session cookie (isPersistent: false).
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
}
