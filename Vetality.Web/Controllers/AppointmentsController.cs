using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Vetality.Web.Authorization;
using Vetality.Web.Models.Entities;
using Vetality.Web.Models.Enums;
using Vetality.Web.Services;
using Vetality.Web.ViewModels;
using Vetality.Web.ViewModels.Appointments;
using Vetality.Web.ViewModels.Pets;

namespace Vetality.Web.Controllers;

// Member's appointments (F11–F13, S2, D19). Only members book (D15); every rule is in AppointmentService (D4).
// Create and Edit share the same view (Form.cshtml).
[Authorize(Roles = Roles.Uye)]
public class AppointmentsController(
    IAppointmentService appointmentService,
    IPetService petService,
    UserManager<ApplicationUser> userManager) : Controller
{
    // From the authentication cookie, never from the form (S8).
    private string UserId => userManager.GetUserId(User)!;

    // Filter (D111): the service does the filtering (D95), always on top of the role's own query (S8).
    // No [ApiController] here, so an invalid value (status=abc) must be checked by hand → 400 page (D115).
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] AppointmentStatus? status)
    {
        if (!ModelState.IsValid)
            return BadRequest();

        var result = await appointmentService.GetOwnedAsync(UserId, new AppointmentFilter(status, From: null, To: null));
        if (!result.Succeeded)
            return BadRequest();

        var total = status is null ? result.Value!.Count : (await appointmentService.GetOwnedAsync(UserId)).Count;
        ViewData["Filter"] = new AppointmentFilterViewModel(status, total);
        return View(result.Value!.Select(ToViewModel).ToList());
    }

    [HttpGet]
    public async Task<IActionResult> Details([FromRoute] int id)
    {
        var appointment = await appointmentService.GetOwnedByIdAsync(UserId, id);
        if (appointment is null)
            return NotFound();   // another member's appointment (D14)

        return View(ToViewModel(appointment));
    }

    // With the buttons the service's rules allow; used by the list (D118) and the details page.
    private AppointmentViewModel ToViewModel(Appointment appointment)
    {
        var model = AppointmentViewModel.FromEntity(appointment, AppointmentViewer.Member);
        model.CanEdit = appointmentService.CanOwnerEdit(appointment);
        model.CanCancel = appointmentService.CanOwnerCancel(appointment);
        return model;
    }

    // ---------- create ----------

    [HttpGet]
    public async Task<IActionResult> Create() => View("Form", await WithOptionsAsync(new AppointmentFormViewModel()));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AppointmentFormViewModel model)
    {
        // Another member's pet is 404 even when other fields are invalid (D14): checked before the form errors.
        if (model.PetId is { } petId && await petService.GetOwnedByIdAsync(UserId, petId) is null)
            return NotFound();

        if (!ModelState.IsValid)
            return View("Form", await WithOptionsAsync(model));

        var result = await appointmentService.CreateAsync(
            UserId, model.PetId!.Value, model.ServiceId!.Value, model.VeterinarianId!.Value, StartTime(model), model.OwnerNote);

        if (!result.Succeeded)
            return await FormErrorsAsync(result, model);

        TempData["Success"] = "Randevu talebiniz alındı. Durumu: Bekliyor.";
        return RedirectToAction(nameof(Details), new { id = result.Value });
    }

    // ---------- edit (D19, D83) ----------

    [HttpGet]
    public async Task<IActionResult> Edit([FromRoute] int id)
    {
        var appointment = await appointmentService.GetOwnedByIdAsync(UserId, id);
        if (appointment is null)
            return NotFound();

        if (!appointmentService.CanOwnerEdit(appointment))
        {
            TempData["Error"] = "Yalnızca Bekliyor durumundaki randevular düzenlenebilir.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var model = new AppointmentFormViewModel
        {
            Id = id,
            PetName = appointment.Pet.Name,
            PetLabel = PetLabel(appointment.Pet),
            ServiceId = appointment.ServiceId,
            VeterinarianId = appointment.VeterinarianId,
            Date = DateOnly.FromDateTime(appointment.StartTime),
            Time = TimeOnly.FromDateTime(appointment.StartTime),
            OwnerNote = appointment.OwnerNote
        };
        return View("Form", await WithOptionsAsync(model));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, AppointmentFormViewModel model)
    {
        // Another member's (or a missing) appointment is 404 before any form error (D14).
        var appointment = await appointmentService.GetOwnedByIdAsync(UserId, id);
        if (appointment is null)
            return NotFound();

        model.Id = id;
        model.PetName = appointment.Pet.Name;
        model.PetLabel = PetLabel(appointment.Pet);
        ModelState.Remove(nameof(model.PetId));   // the pet does not change and is not posted (D83)

        if (!ModelState.IsValid)
            return View("Form", await WithOptionsAsync(model));

        var result = await appointmentService.UpdateAsync(
            UserId, id, model.ServiceId!.Value, model.VeterinarianId!.Value, StartTime(model), model.OwnerNote);

        if (!result.Succeeded)
            return await FormErrorsAsync(result, model);

        TempData["Success"] = "Randevu güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------- cancel (D23, D74) ----------

    // No confirmation page (as pet delete, D69). toList: the button on the list goes back to the list (D118).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel([FromRoute] int id, [FromQuery] bool toList)
    {
        var result = await appointmentService.CancelByOwnerAsync(UserId, id);
        if (result.ErrorType == ServiceErrorType.NotFound)
            return NotFound();

        if (result.Succeeded)
            TempData["Success"] = "Randevu iptal edildi.";
        else
            TempData["Error"] = string.Join(" ", result.Errors);
        return toList ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(Details), new { id });
    }

    // ---------- JSON for the jQuery form (D72) ----------

    // Active veterinarians who offer the service.
    [HttpGet]
    public async Task<IActionResult> Veterinarians([FromQuery] int serviceId)
    {
        var veterinarians = await appointmentService.GetVeterinariansForServiceAsync(serviceId);
        return Json(veterinarians.Select(v => new
        {
            id = v.Id,
            name = VeterinarianName.Short(v),
            specialties = string.Join(", ", v.Specialties.Select(s => s.Specialty.Name))
        }));
    }

    // Start times of the day, e.g. [{ "time": "09:00", "free": true }]; taken ones are drawn disabled (D118).
    // With appointmentId (edit form) the appointment's own time counts as free — only for the member's own
    // Pending appointment, else 404 (S8).
    // A failed rule → 400 with the reason.
    [HttpGet]
    public async Task<IActionResult> Slots([FromQuery] int veterinarianId, [FromQuery] int serviceId, [FromQuery] DateOnly date, [FromQuery] int? appointmentId)
    {
        var result = await appointmentService.GetDaySlotsAsync(UserId, appointmentId, veterinarianId, serviceId, date);

        if (result.ErrorType == ServiceErrorType.NotFound)
            return NotFound();
        if (!result.Succeeded)
            return BadRequest(new { errors = result.Errors });

        return Json(result.Value!.Select(s => new
        {
            time = s.Start.ToString("HH:mm", CultureInfo.InvariantCulture),
            free = s.IsFree
        }));
    }

    // ---------- helpers ----------

    private static string PetLabel(Pet pet) => $"{pet.Name} ({PetViewModel.KindOf(pet)})";

    // Date + time → clinic local time, Kind=Unspecified (D29, D42). Called after ModelState.IsValid.
    private static DateTime StartTime(AppointmentFormViewModel model) => model.Date!.Value.ToDateTime(model.Time!.Value);

    private async Task<IActionResult> FormErrorsAsync(ServiceResult result, AppointmentFormViewModel model)
    {
        if (result.ErrorType == ServiceErrorType.NotFound)
            return NotFound();

        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error);
        return View("Form", await WithOptionsAsync(model));   // choices stay; jQuery reloads the lists with them
    }

    private async Task<AppointmentFormViewModel> WithOptionsAsync(AppointmentFormViewModel model)
    {
        model.Pets = (await petService.GetOwnedAsync(UserId))   // own pets only (S8)
            .Select(p => new SelectListItem($"{p.Name} ({PetViewModel.KindOf(p)})", p.Id.ToString()))
            .ToList();
        model.Services = (await appointmentService.GetBookableServicesAsync())   // active services only
            .Select(s => new BookingService(s.Id, s.Name, s.DurationMinutes, s.Price))
            .ToList();
        return model;
    }
}
