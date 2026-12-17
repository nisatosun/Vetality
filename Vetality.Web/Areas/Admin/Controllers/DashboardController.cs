using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetality.Web.Authorization;
using Vetality.Web.Models.Enums;
using Vetality.Web.Services;
using Vetality.Web.ViewModels.Admin;
using Vetality.Web.ViewModels.Appointments;

namespace Vetality.Web.Areas.Admin.Controllers;

// Admin panel entry point (S4, D108): four numbers, pending appointments, links to the admin screens.
// [Area]      → this controller belongs to the "Admin" area (URL: /Admin/...).
// [Authorize] → on the class, so every action here (now and later) requires the Admin role (S6):
//               anonymous → login page, signed in without the role → AccessDenied.
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class DashboardController(
    IVeterinarianService veterinarianService,
    IAppointmentService appointmentService,
    IPetService petService) : Controller
{
    private const int PendingRows = 5;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        // Only existing service methods (D110): "active" and "pending" are defined there, here we just count.
        var veterinarians = await veterinarianService.GetActiveAsync(specialtyId: null, serviceId: null);
        var services = await appointmentService.GetBookableServicesAsync();
        var pets = await petService.GetAllForAdminAsync();

        // No dates in the filter, so it cannot be invalid: Value is always set.
        var pending = (await appointmentService.GetAllForAdminAsync(
            new AppointmentFilter(AppointmentStatus.Pending, From: null, To: null))).Value!;

        return View(new DashboardViewModel
        {
            ActiveVeterinarians = veterinarians.Count,
            PendingAppointments = pending.Count,
            ActiveServices = services.Count,
            Pets = pets.Count,
            // Display order only: the earliest start first, so overdue requests are on top.
            Pending = pending.OrderBy(a => a.StartTime).Take(PendingRows)
                .Select(a => AppointmentViewModel.FromEntity(a, AppointmentViewer.Admin)).ToList()
        });
    }
}
