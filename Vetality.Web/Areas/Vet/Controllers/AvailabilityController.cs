using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Vetality.Web.Authorization;
using Vetality.Web.Models.Entities;
using Vetality.Web.Services;
using Vetality.Web.ViewModels.Appointments;

namespace Vetality.Web.Areas.Vet.Controllers;

// The veterinarian's own weekly working hours (F6, D121). The profile is found by the signed-in user's id,
// never by an id from the form or the address (S8); inactive veterinarian → 404 (D80a).
[Area("Vet")]
[Authorize(Roles = Roles.Veteriner)]
public class AvailabilityController(
    IVeterinarianService veterinarianService,
    UserManager<ApplicationUser> userManager) : Controller
{
    private string UserId => userManager.GetUserId(User)!;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var veterinarian = await veterinarianService.GetOwnAsync(UserId);
        if (veterinarian is null)
            return NotFound();

        // Monday first; a day with several windows has one row for each, a day off one unchecked row.
        var days = Enumerable.Range(1, 7).Select(i => (DayOfWeek)(i % 7)).SelectMany(day =>
        {
            var windows = veterinarian.Availabilities.Where(a => a.DayOfWeek == day)
                .Select(a => new WorkingDayRow { DayOfWeek = day, IsWorking = true, StartTime = a.StartTime, EndTime = a.EndTime })
                .ToList();
            return windows.Count > 0 ? windows : [new WorkingDayRow { DayOfWeek = day }];
        }).ToList();

        return Page(new WorkingWeekViewModel { Days = days }, veterinarian);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(WorkingWeekViewModel model)
    {
        var veterinarian = await veterinarianService.GetOwnAsync(UserId);
        if (veterinarian is null)
            return NotFound();

        var working = model.Days.Where(d => d.IsWorking).ToList();
        if (working.Any(d => d.StartTime is null || d.EndTime is null))
            ModelState.AddModelError(string.Empty, "Çalışılan günlerde başlangıç ve bitiş saati zorunludur.");
        if (!ModelState.IsValid)
            return Page(model, veterinarian);

        var result = await veterinarianService.SaveOwnWeekAsync(UserId, working.Select(d => new VeterinarianAvailability
        {
            DayOfWeek = d.DayOfWeek,
            StartTime = d.StartTime!.Value,
            EndTime = d.EndTime!.Value
        }).ToList());
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error);
            return Page(model, veterinarian);
        }

        TempData["Success"] = "Çalışma saatleriniz güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    private ViewResult Page(WorkingWeekViewModel model, Veterinarian veterinarian)
    {
        model.Specialties = veterinarian.Specialties.Select(s => s.Specialty.Name).ToList();
        model.Services = veterinarian.ServiceOfferings.Where(o => o.Service.IsActive)
            .Select(o => new WorkingWeekService(o.Service.Name, o.Service.DurationMinutes)).ToList();
        return View("Index", model);
    }
}
