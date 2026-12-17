using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Vetality.Web.Authorization;
using Vetality.Web.Models.Entities;
using Vetality.Web.Models.Enums;
using Vetality.Web.Services;
using Vetality.Web.ViewModels;
using Vetality.Web.ViewModels.Appointments;
using Vetality.Web.ViewModels.Pets;

namespace Vetality.Web.Areas.Admin.Controllers;

// Admin sees all appointments, changes their status (§5.2) and can delete them (D15, D19).
// No create/edit: only members book (D15). Uses the service's "ForAdmin"/"ByAdmin" methods,
// which have no ownership check — safe only behind this role check (D66).
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class AppointmentsController(
    IAppointmentService appointmentService, IVeterinarianService veterinarianService) : Controller
{
    // Filter (D111): the service does the filtering (D95), always on top of the role's own query (S8).
    // No [ApiController] here, so an invalid value (status=abc) must be checked by hand → 400 page (D115).
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] AppointmentStatus? status, [FromQuery] int? veterinarianId)
    {
        if (!ModelState.IsValid)
            return BadRequest();

        var result = await appointmentService.GetAllForAdminAsync(new AppointmentFilter(status, From: null, To: null, veterinarianId));
        if (!result.Succeeded)
            return BadRequest();

        var total = status is null ? result.Value!.Count
            : (await appointmentService.GetAllForAdminAsync(new AppointmentFilter(null, null, null, veterinarianId))).Value!.Count;
        // Inactive veterinarians too: they still have past appointments.
        var veterinarians = (await veterinarianService.GetAllAsync())
            .Select(v => new SelectListItem(VeterinarianName.Short(v), v.Id.ToString(), v.Id == veterinarianId)).ToList();
        ViewData["Filter"] = new AppointmentFilterViewModel(status, total, VeterinarianId: veterinarianId, Veterinarians: veterinarians);
        return View(result.Value!.Select(ToViewModel).ToList());
    }

    [HttpGet]
    public Task<IActionResult> Details([FromRoute] int id) => DetailsViewAsync(id, new AppointmentRejectViewModel());

    // Each button posts to its own action; all of them call the same service method (§5.2 in one place).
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
            return await DetailsViewAsync(id, model);   // reason empty/too long: the typed text stays

        var result = await appointmentService.ChangeStatusByAdminAsync(id, AppointmentStatus.Rejected, model.Reason);
        if (result.ErrorType == ServiceErrorType.Validation)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(nameof(model.Reason), error);
            return await DetailsViewAsync(id, model);
        }
        return AfterChange(id, result, "Randevu reddedildi.", toList);
    }

    // Permanent delete, any status (D19); the examination note goes with it (cascade).
    // POST + antiforgery, no confirmation page (as D69).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete([FromRoute] int id)
    {
        var result = await appointmentService.DeleteByAdminAsync(id);
        if (!result.Succeeded)
            return NotFound();

        TempData["Success"] = "Randevu kalıcı olarak silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- examination note (F10, D75): add or edit, Completed only ----------

    [HttpGet]
    public async Task<IActionResult> ExaminationNote([FromRoute] int id)
    {
        var appointment = await appointmentService.GetByIdForAdminAsync(id);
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
        var appointment = await appointmentService.GetByIdForAdminAsync(id);
        if (appointment is null)
            return NotFound();
        NoteModel(appointment, model);

        if (!ModelState.IsValid)
            return View("ExaminationNote", model);

        var result = await appointmentService.SaveExaminationNoteByAdminAsync(id, model.Diagnosis, model.Treatment, model.Notes);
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

    // ---------- helpers ----------

    private async Task<IActionResult> ChangeStatusAsync(int id, AppointmentStatus newStatus, string successMessage, bool toList = false)
    {
        var result = await appointmentService.ChangeStatusByAdminAsync(id, newStatus, rejectionReason: null);
        return AfterChange(id, result, successMessage, toList);
    }

    // Success or a status problem (Conflict) → back to the details page with the message.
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
        var appointment = await appointmentService.GetByIdForAdminAsync(id);
        if (appointment is null)
            return NotFound();

        ViewData["RejectModel"] = rejectModel;
        return View("Details", ToViewModel(appointment));
    }

    // With the buttons the service's transition table allows now (§5.2); used by the list (D118) and the details page.
    private AppointmentViewModel ToViewModel(Appointment appointment)
    {
        var model = AppointmentViewModel.FromEntity(appointment, AppointmentViewer.Admin);
        model.CanApprove = appointmentService.CanAdminChangeTo(appointment, AppointmentStatus.Approved);
        model.CanReject = appointmentService.CanAdminChangeTo(appointment, AppointmentStatus.Rejected);
        model.CanCancel = appointmentService.CanAdminChangeTo(appointment, AppointmentStatus.Cancelled);
        model.CanComplete = appointmentService.CanAdminChangeTo(appointment, AppointmentStatus.Completed);
        model.CanWriteNote = appointmentService.CanWriteExaminationNote(appointment);
        return model;
    }
}
