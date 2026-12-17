using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Vetality.Web.Authorization;
using Vetality.Web.Models.Entities;
using Vetality.Web.Services;
using Vetality.Web.ViewModels.Account;

namespace Vetality.Web.Controllers;

// Register, login, logout, access denied (S5, S6, D30).
// Thin controller: registration rules live in AccountService; signing in/out only
// creates or removes the authentication cookie, so SignInManager is used here directly.
public class AccountController(
    IAccountService accountService,
    IClinicService clinicService,
    SignInManager<ApplicationUser> signInManager) : Controller
{
    // ---------- Register (S5, F7) ----------

    [HttpGet]
    public IActionResult Register() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        // Server-side check of the DataAnnotations (S3) — never trust the browser alone.
        if (!ModelState.IsValid)
            return View(model);

        var result = await accountService.RegisterMemberAsync(
            model.FirstName, model.LastName, model.Email, model.Password);

        if (!result.Succeeded)
        {
            // string.Empty key = model-level error → shown by asp-validation-summary="ModelOnly".
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error);
            return View(model);
        }

        // The service has already committed the user + Uye role; now create the cookie.
        await signInManager.SignInAsync(result.Value!, isPersistent: false);
        return RedirectToAction("Index", "Pets");   // always a member → the member's panel (D109)
    }

    // ---------- Login (S6, D50) ----------

    // returnUrl: the protected page the user was trying to open (added by the cookie
    // middleware, LoginPath in Program.cs).
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
            return View(model);

        // User name = e-mail (D46). isPersistent: "Beni hatırla" (D118).
        // lockoutOnFailure: true → wrong attempts are counted (5 → 5 min lock, D50).
        var result = await signInManager.PasswordSignInAsync(
            model.Email, model.Password, isPersistent: model.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            // Only redirect to addresses inside this site; an external returnUrl
            // (e.g. https://evil.example) would be an open redirect.
            if (Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl);
            return await RedirectToPanelAsync(model.Email);
        }

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty,
                "Çok fazla hatalı giriş denemesi yapıldı. Hesabınız geçici olarak kilitlendi; lütfen birkaç dakika sonra tekrar deneyin.");
        }
        else
        {
            // One message for "no such e-mail" and "wrong password": telling them apart
            // would reveal which e-mail addresses have an account.
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
        }

        return View(model);
    }

    // No returnUrl → the start page of the user's role (D108, D109).
    // User (the cookie's claims) is still empty in the login request itself, so the role is read from the database.
    private async Task<IActionResult> RedirectToPanelAsync(string email)
    {
        var users = signInManager.UserManager;
        var user = await users.FindByEmailAsync(email);
        if (user is null)
            return RedirectToAction("Index", "Home");

        if (await users.IsInRoleAsync(user, Roles.Admin))
            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        if (await users.IsInRoleAsync(user, Roles.Veteriner))
            return RedirectToAction("Index", "Appointments", new { area = "Vet" });
        return RedirectToAction("Index", "Pets");
    }

    // ---------- Forgotten password (D118) ----------

    // The project sends no e-mail (D46), so there is no reset link: the page shows how to reach the clinic.
    [HttpGet]
    public async Task<IActionResult> ForgotPassword() => View(await clinicService.GetInfoAsync());

    // ---------- Logout ----------

    // POST + anti-forgery: a GET logout could be triggered by another site
    // (e.g. an <img src=".../Account/Logout">) without the user's intent.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    // ---------- Access denied (S6) ----------

    // Signed in, but the role is not allowed (AccessDeniedPath in Program.cs).
    [HttpGet]
    public IActionResult AccessDenied() => View();
}
