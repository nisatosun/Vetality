using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Vetality.Web.Authorization;
using Vetality.Web.Models.Entities;
using Vetality.Web.Models.Enums;
using Vetality.Web.Services;
using Vetality.Web.ViewModels.Appointments;
using Vetality.Web.ViewModels.Pets;

namespace Vetality.Web.Areas.Vet.Controllers;

// Veterinarian panel (S6, F14): the veterinarian's own appointments; approve, reject, cancel, complete.
// "Own" and "active" are checked by AppointmentService on every call (D4, D14, D80a): another
// veterinarian's appointment — or any appointment of an inactive veterinarian — is 404.
[Area("Vet")]
[Authorize(Roles = Roles.Veteriner)]
public class AppointmentsController(
    IAppointmentService appointmentService,
    UserManager<ApplicationUser> userManager) : Controller
{
    // From the authentication cookie, never from the form or the URL (S8).
    private string UserId => userManager.GetUserId(User)!;

    // Filter (D111): the service does the filtering (D95), always on top of the role's own query (S8).
    // No [ApiController] here, so an invalid value (status=abc) must be checked by hand → 400 page (D115).
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] AppointmentStatus? status, [FromQuery] DateOnly? date)
    {
        if (!ModelState.IsValid)
            return BadRequest();

        var result = await appointmentService.GetAllForVeterinarianAsync(UserId, new AppointmentFilter(status, From: date, To: date));
        if (!result.Succeeded)
            return BadRequest();

        // Display order only: the service returns newest first; one day reads better from morning to evening.
        var appointments = date is null ? result.Value! : result.Value!.OrderBy(a => a.StartTime).ToList();

        var total = status is null ? appointments.Count
            : (await appointmentService.GetAllForVeterinarianAsync(UserId, new AppointmentFilter(null, From: date, To: date))).Value!.Count;
        ViewData["Filter"] = new AppointmentFilterViewModel(status, total, date, ShowDate: true);
        return View(appointments.Select(ToViewModel).ToList());
    }

    [HttpGet]
    public Task<IActionResult> Details([FromRoute] int id) => DetailsViewAsync(id, new AppointmentRejectViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Approve([FromRoute] int id, [FromQuery] bool toList) =>
        ChangeStatusAsync(id, AppointmentStatus.Approved, "Randevu onaylandı.", toList);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Cancel([FromRoute] int id, [FromQuery] bool toList) =>
        ChangeStatusAsync(id, AppointmentStatus.Cancelled, "Randevu iptal edildi.", toList);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Complete([FromRoute] int id) => ChangeStatusAsync(id, AppointmentStatus.Completed, "Randevu tamamlandı olarak işaretlendi.");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject([FromRoute] int id, AppointmentRejectViewModel model, [FromQuery] bool toList)
    {
        if (!ModelState.IsValid)
            return await DetailsViewAsync(id, model);   // 404 for another's appointment, else the form with the error

        var result = await appointmentService.ChangeStatusByVeterinarianAsync(UserId, id, AppointmentStatus.Rejected, model.Reason);
        if (result.ErrorType == ServiceErrorType.Validation)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(nameof(model.Reason), error);
            return await DetailsViewAsync(id, model);
        }
        return AfterChange(id, result, "Randevu reddedildi.", toList);
    }

    // "Tamamla & Not Yaz" on the list (D118): completes, then opens the note form. If it cannot be completed, the
    // details page shows why.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CompleteAndWriteNote([FromRoute] int id)
    {
        var result = await appointmentService.ChangeStatusByVeterinarianAsync(UserId, id, AppointmentStatus.Completed, rejectionReason: null);
        return result.Succeeded
            ? RedirectToAction(nameof(ExaminationNote), new { id })
            : AfterChange(id, result, successMessage: "", toList: false);
    }

    // ---------- examination note (F10, D75): add or edit, Completed only ----------

    [HttpGet]
    public async Task<IActionResult> ExaminationNote([FromRoute] int id)
    {
        var appointment = await appointmentService.GetByIdForVeterinarianAsync(UserId, id);
        if (appointment is null)
            return NotFound();

        if (!appointmentService.CanWriteExaminationNote(appointment))
        {
            TempData["Error"] = "Muayene notu yalnızca tamamlanmış randevuya girilebilir.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var model = NoteModel(appointment, new ExaminationNoteViewModel
        {
            Diagnosis = appointment.ExaminationNote?.Diagnosis,
            Treatment = appointment.ExaminationNote?.Treatment,
            Notes = appointment.ExaminationNote?.Notes
        });
        return View("ExaminationNote", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ExaminationNote([FromRoute] int id, ExaminationNoteViewModel model)
    {
        // 404 first for a missing / not-own appointment (D14), before any form error.
        var appointment = await appointmentService.GetByIdForVeterinarianAsync(UserId, id);
        if (appointment is null)
            return NotFound();
        NoteModel(appointment, model);

        if (!ModelState.IsValid)
            return View("ExaminationNote", model);

        var result = await appointmentService.SaveExaminationNoteByVeterinarianAsync(UserId, id, model.Diagnosis, model.Treatment, model.Notes);
        if (result.ErrorType == ServiceErrorType.NotFound)
            return NotFound();
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error);
            return View("ExaminationNote", model);
        }

        TempData["Success"] = "Muayene notu kaydedildi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // Summary fields shown above the form.
    private static ExaminationNoteViewModel NoteModel(Appointment appointment, ExaminationNoteViewModel model)
    {
        model.AppointmentId = appointment.Id;
        model.PetName = appointment.Pet.Name;
        model.PetKind = PetViewModel.KindOf(appointment.Pet);
        model.ServiceName = appointment.Service.Name;
        model.StartTime = appointment.StartTime;
        model.IsNew = appointment.ExaminationNote is null;
        return model;
    }

    // ---------- helpers (HTTP only; the rules are in AppointmentService) ----------

    private async Task<IActionResult> ChangeStatusAsync(int id, AppointmentStatus newStatus, string successMessage, bool toList = false)
    {
        var result = await appointmentService.ChangeStatusByVeterinarianAsync(UserId, id, newStatus, rejectionReason: null);
        return AfterChange(id, result, successMessage, toList);
    }

    private IActionResult AfterChange(int id, ServiceResult result, string successMessage, bool toList)
    {
        if (result.ErrorType == ServiceErrorType.NotFound)
            return NotFound();

        if (result.Succeeded)
            TempData["Success"] = successMessage;
        else
            TempData["Error"] = string.Join(" ", result.Errors);
        return toList ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(Details), new { id });
    }

    private async Task<IActionResult> DetailsViewAsync(int id, AppointmentRejectViewModel rejectModel)
    {
        var appointment = await appointmentService.GetByIdForVeterinarianAsync(UserId, id);
        if (appointment is null)
            return NotFound();

        ViewData["RejectModel"] = rejectModel;
        return View("Details", ToViewModel(appointment));
    }

    // With the buttons the service's transition table allows now (§5.2); used by the list (D118) and the details page.
    private AppointmentViewModel ToViewModel(Appointment appointment)
    {
        var model = AppointmentViewModel.FromEntity(appointment, AppointmentViewer.Veterinarian);
        model.CanApprove = appointmentService.CanVeterinarianChangeTo(appointment, AppointmentStatus.Approved);
        model.CanReject = appointmentService.CanVeterinarianChangeTo(appointment, AppointmentStatus.Rejected);
        model.CanCancel = appointmentService.CanVeterinarianChangeTo(appointment, AppointmentStatus.Cancelled);
        model.CanComplete = appointmentService.CanVeterinarianChangeTo(appointment, AppointmentStatus.Completed);
        model.CanWriteNote = appointmentService.CanWriteExaminationNote(appointment);
        return model;
    }
}
