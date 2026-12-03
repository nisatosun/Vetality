using Microsoft.AspNetCore.Identity;

namespace Vetality.Web.Authorization;

// Identity produces its validation errors (password rules, duplicate e-mail ...) through
// IdentityErrorDescriber, in English by default. We override only the messages a user can
// see on the Register / Login screens (S1, S3: clear error messages in the UI language).
// Any message not overridden here falls back to Identity's English default.
public class TurkishIdentityErrorDescriber : IdentityErrorDescriber
{
    // --- User name / e-mail (user name = e-mail, D46) ---

    // UserName equals Email, so a duplicate address triggers both DuplicateUserName and
    // DuplicateEmail. Both return the same text; the service shows it once.
    public override IdentityError DuplicateUserName(string userName) => new()
    {
        Code = nameof(DuplicateUserName),
        Description = "Bu e-posta adresiyle kayıtlı bir hesap zaten var."
    };

    public override IdentityError DuplicateEmail(string email) => new()
    {
        Code = nameof(DuplicateEmail),
        Description = "Bu e-posta adresiyle kayıtlı bir hesap zaten var."
    };

    public override IdentityError InvalidEmail(string? email) => new()
    {
        Code = nameof(InvalidEmail),
        Description = "Geçerli bir e-posta adresi girin."
    };

    // The user name is the e-mail; Identity only allows a-z, A-Z, 0-9 and -._@+ in it.
    public override IdentityError InvalidUserName(string? userName) => new()
    {
        Code = nameof(InvalidUserName),
        Description = "E-posta adresi yalnızca İngilizce harf, rakam ve - . _ @ + karakterlerini içerebilir."
    };

    // --- Password rules (Identity defaults + RequiredLength = 8, D45) ---

    public override IdentityError PasswordTooShort(int length) => new()
    {
        Code = nameof(PasswordTooShort),
        Description = $"Şifre en az {length} karakter olmalıdır."
    };

    public override IdentityError PasswordRequiresDigit() => new()
    {
        Code = nameof(PasswordRequiresDigit),
        Description = "Şifre en az bir rakam (0-9) içermelidir."
    };

    public override IdentityError PasswordRequiresLower() => new()
    {
        Code = nameof(PasswordRequiresLower),
        Description = "Şifre en az bir küçük harf (a-z) içermelidir."
    };

    public override IdentityError PasswordRequiresUpper() => new()
    {
        Code = nameof(PasswordRequiresUpper),
        Description = "Şifre en az bir büyük harf (A-Z) içermelidir."
    };

    public override IdentityError PasswordRequiresNonAlphanumeric() => new()
    {
        Code = nameof(PasswordRequiresNonAlphanumeric),
        Description = "Şifre en az bir özel karakter (ör. ! . * -) içermelidir."
    };

    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) => new()
    {
        Code = nameof(PasswordRequiresUniqueChars),
        Description = $"Şifre en az {uniqueChars} farklı karakter içermelidir."
    };

    // Fallback for unexpected failures.
    public override IdentityError DefaultError() => new()
    {
        Code = nameof(DefaultError),
        Description = "Beklenmeyen bir hata oluştu. Lütfen tekrar deneyin."
    };
}
