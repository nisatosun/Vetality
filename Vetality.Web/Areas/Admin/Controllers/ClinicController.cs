using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetality.Web.Authorization;
using Vetality.Web.Models.Entities;
using Vetality.Web.Services;
using Vetality.Web.ViewModels.Admin;

namespace Vetality.Web.Areas.Admin.Controllers;

// Clinic information and working hours (F1). Thin: the rules are in ClinicService (D4).
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class ClinicController(IClinicService clinicService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var info = await clinicService.GetInfoAsync();
        var workingHours = await clinicService.GetWorkingHoursAsync();

        return View(new ClinicEditViewModel
        {
            Name = info.Name,
            Address = info.Address,
            Phone = info.Phone,
            Email = info.Email,
            Description = info.Description,
            WorkingHours = workingHours.Select(h => new WorkingHourViewModel
            {
                DayOfWeek = h.DayOfWeek,
                IsClosed = h.IsClosed,
                OpenTime = h.OpenTime,
                CloseTime = h.CloseTime
            }).ToList()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ClinicEditViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var info = new ClinicInfo
        {
            Name = model.Name,
            Address = model.Address,
            Phone = model.Phone,
            Email = model.Email,
            Description = model.Description
        };
        var workingHours = model.WorkingHours.Select(h => new ClinicWorkingHour
        {
            DayOfWeek = h.DayOfWeek,
            IsClosed = h.IsClosed,
            OpenTime = h.OpenTime,
            CloseTime = h.CloseTime
        }).ToList();

        var result = await clinicService.UpdateAsync(info, workingHours);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error);
            return View(model);
        }

        return RedirectToAction("Index", "Dashboard");
    }
}
