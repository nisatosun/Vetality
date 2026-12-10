using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Vetality.Web.Authorization;
using Vetality.Web.Models.Entities;
using Vetality.Web.Services;
using Vetality.Web.ViewModels.Appointments;

namespace Vetality.Web.Controllers;

// Member's appointments (F11–F13). Only members book (D15); every rule is in AppointmentService (D4).
[Authorize(Roles = Roles.Uye)]
public class AppointmentsController(
    IAppointmentService appointmentService,
    IPetService petService,
    UserManager<ApplicationUser> userManager) : Controller
{
    // From the authentication cookie, never from the form (S8).
    private string UserId => userManager.GetUserId(User)!;

    [HttpGet]
    public async Task<IActionResult> Create() => View(await WithOptionsAsync(new AppointmentCreateViewModel()));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AppointmentCreateViewModel model)
    {
        // Another member's pet is 404 even when other fields are invalid (D14): checked before the form errors.
        if (model.PetId is { } petId && await petService.GetOwnedByIdAsync(UserId, petId) is null)
            return NotFound();

        if (!ModelState.IsValid)
            return View(await WithOptionsAsync(model));

        // Date + time → clinic local time, Kind=Unspecified (D29, D42).
        var startTime = model.Date!.Value.ToDateTime(model.Time!.Value);
        var result = await appointmentService.CreateAsync(
            UserId, model.PetId!.Value, model.ServiceId!.Value, model.VeterinarianId!.Value, startTime, model.OwnerNote);

        if (result.ErrorType == ServiceErrorType.NotFound)
            return NotFound();   // another member's pet (D14)

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error);
            return View(await WithOptionsAsync(model));   // choices stay; jQuery reloads the lists with them
        }

        // Until the list/details pages (Step 2): back to an empty form with a message.
        TempData["Success"] = $"Randevu talebiniz alındı ({startTime:dd.MM.yyyy HH:mm}). Durumu: Bekliyor.";
        return RedirectToAction(nameof(Create));
    }

    // ---------- JSON for the jQuery form (D72) ----------

    // Active veterinarians who offer the service.
    [HttpGet]
    public async Task<IActionResult> Veterinarians(int serviceId)
    {
        var veterinarians = await appointmentService.GetVeterinariansForServiceAsync(serviceId);
        return Json(veterinarians.Select(v => new
        {
            id = v.Id,
            name = $"{v.User.FirstName} {v.User.LastName} ({v.Title})"
        }));
    }

    // Free start times, e.g. ["09:00", "09:15"]. A failed rule → 400 with the reason.
    [HttpGet]
    public async Task<IActionResult> Slots(int veterinarianId, int serviceId, DateOnly date)
    {
        var result = await appointmentService.GetAvailableSlotsAsync(veterinarianId, serviceId, date);
        if (!result.Succeeded)
            return BadRequest(new { errors = result.Errors });

        return Json(result.Value!.Select(s => s.ToString("HH:mm", CultureInfo.InvariantCulture)));
    }

    private async Task<AppointmentCreateViewModel> WithOptionsAsync(AppointmentCreateViewModel model)
    {
        model.Pets = (await petService.GetOwnedAsync(UserId))   // own pets only (S8)
            .Select(p => new SelectListItem(p.Name, p.Id.ToString()))
            .ToList();
        model.Services = (await appointmentService.GetBookableServicesAsync())   // active services only
            .Select(s => new SelectListItem($"{s.Name} – {s.DurationMinutes} dk – {s.Price.ToString("C")}", s.Id.ToString()))
            .ToList();
        return model;
    }
}
