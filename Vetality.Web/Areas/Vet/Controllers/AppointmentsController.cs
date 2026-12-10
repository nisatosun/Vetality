using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Vetality.Web.Authorization;
using Vetality.Web.Models.Entities;
using Vetality.Web.Models.Enums;
using Vetality.Web.Services;
using Vetality.Web.ViewModels.Appointments;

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

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var appointments = await appointmentService.GetAllForVeterinarianAsync(UserId);
        return View(appointments.Select(a => AppointmentViewModel.FromEntity(a, AppointmentViewer.Veterinarian)).ToList());
    }

    [HttpGet]
    public Task<IActionResult> Details(int id) => DetailsViewAsync(id, new AppointmentRejectViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Approve(int id) => ChangeStatusAsync(id, AppointmentStatus.Approved, "Randevu onaylandı.");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Cancel(int id) => ChangeStatusAsync(id, AppointmentStatus.Cancelled, "Randevu iptal edildi.");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Complete(int id) => ChangeStatusAsync(id, AppointmentStatus.Completed, "Randevu tamamlandı olarak işaretlendi.");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, AppointmentRejectViewModel model)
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
        return AfterChange(id, result, "Randevu reddedildi.");
    }

    // ---------- helpers (HTTP only; the rules are in AppointmentService) ----------

    private async Task<IActionResult> ChangeStatusAsync(int id, AppointmentStatus newStatus, string successMessage)
    {
        var result = await appointmentService.ChangeStatusByVeterinarianAsync(UserId, id, newStatus, rejectionReason: null);
        return AfterChange(id, result, successMessage);
    }

    private IActionResult AfterChange(int id, ServiceResult result, string successMessage)
    {
        if (result.ErrorType == ServiceErrorType.NotFound)
            return NotFound();

        if (result.Succeeded)
            TempData["Success"] = successMessage;
        else
            TempData["Error"] = string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<IActionResult> DetailsViewAsync(int id, AppointmentRejectViewModel rejectModel)
    {
        var appointment = await appointmentService.GetByIdForVeterinarianAsync(UserId, id);
        if (appointment is null)
            return NotFound();

        var model = AppointmentViewModel.FromEntity(appointment, AppointmentViewer.Veterinarian);
        model.CanApprove = appointmentService.CanVeterinarianChangeTo(appointment, AppointmentStatus.Approved);
        model.CanReject = appointmentService.CanVeterinarianChangeTo(appointment, AppointmentStatus.Rejected);
        model.CanCancel = appointmentService.CanVeterinarianChangeTo(appointment, AppointmentStatus.Cancelled);
        model.CanComplete = appointmentService.CanVeterinarianChangeTo(appointment, AppointmentStatus.Completed);
        ViewData["RejectModel"] = rejectModel;
        return View("Details", model);
    }
}
