using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetality.Web.Authorization;
using Vetality.Web.Models.Entities;
using Vetality.Web.Services;
using Vetality.Web.ViewModels.Admin;

namespace Vetality.Web.Areas.Admin.Controllers;

// Veterinarian CRUD (F3, S2) with specialties (F4), services (F5) and availability (F6).
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class VeterinariansController(
    IVeterinarianService veterinarianService,
    ISpecialtyService specialtyService,
    IServiceCatalogService serviceCatalogService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var veterinarians = await veterinarianService.GetAllAsync();
        return View(veterinarians.Select(ToViewModel).ToList());
    }

    [HttpGet]
    public async Task<IActionResult> Details([FromRoute] int id)
    {
        var veterinarian = await veterinarianService.GetByIdAsync(id);
        return veterinarian is null ? NotFound() : View(ToViewModel(veterinarian));
    }

    [HttpGet]
    public Task<IActionResult> Create() => FormAsync(new VeterinarianCreateViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinarianCreateViewModel model)
    {
        if (!ModelState.IsValid)
            return await FormAsync(model);

        return await FormResultAsync(await veterinarianService.CreateAsync(ToEntity(model), model.Password), model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit([FromRoute] int id)
    {
        var veterinarian = await veterinarianService.GetByIdAsync(id);
        return veterinarian is null ? NotFound() : await FormAsync(ToViewModel(veterinarian));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, VeterinarianViewModel model)
    {
        if (!ModelState.IsValid)
            return await FormAsync(model);

        return await FormResultAsync(await veterinarianService.UpdateAsync(id, ToEntity(model)), model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete([FromRoute] int id)
    {
        var result = await veterinarianService.DeleteAsync(id);
        return result.Succeeded ? RedirectToAction("Index") : NotFound();
    }

    // The form is on the details page, so errors are shown there.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAvailability([FromRoute] int id, AvailabilityViewModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await veterinarianService.AddAvailabilityAsync(new VeterinarianAvailability
            {
                VeterinarianId = id,
                DayOfWeek = model.DayOfWeek,
                StartTime = model.StartTime!.Value,   // not null: [Required] passed
                EndTime = model.EndTime!.Value
            });
            if (result.Succeeded)
                return RedirectToAction("Details", new { id });

            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error);
        }

        var veterinarian = await veterinarianService.GetByIdAsync(id);
        return veterinarian is null ? NotFound() : View("Details", ToViewModel(veterinarian));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAvailability([FromRoute] int id, [FromQuery] int availabilityId)
    {
        var result = await veterinarianService.DeleteAvailabilityAsync(id, availabilityId);
        return result.Succeeded ? RedirectToAction("Details", new { id }) : NotFound();
    }

    // Loads the checkbox options, then shows the view named after the current action (Create or Edit).
    private async Task<IActionResult> FormAsync(VeterinarianViewModel model)
    {
        ViewBag.Specialties = await specialtyService.GetAllAsync();
        ViewBag.Services = (await serviceCatalogService.GetAllAsync()).Where(s => s.IsActive);
        return View(model);
    }

    // Service result → HTTP (D51).
    private async Task<IActionResult> FormResultAsync(ServiceResult result, VeterinarianViewModel model)
    {
        if (result.Succeeded)
            return RedirectToAction("Index");

        if (result.ErrorType == ServiceErrorType.NotFound)
            return NotFound();

        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error);
        return await FormAsync(model);
    }

    private static VeterinarianViewModel ToViewModel(Veterinarian veterinarian) => new()
    {
        Id = veterinarian.Id,
        FirstName = veterinarian.User.FirstName,
        LastName = veterinarian.User.LastName,
        Email = veterinarian.User.Email!,
        PhoneNumber = veterinarian.User.PhoneNumber,
        Title = veterinarian.Title,
        Bio = veterinarian.Bio,
        IsActive = veterinarian.IsActive,
        SpecialtyIds = veterinarian.Specialties.Select(s => s.SpecialtyId).ToList(),
        ServiceIds = veterinarian.ServiceOfferings.Select(o => o.ServiceId).ToList(),
        SpecialtyNames = veterinarian.Specialties.Select(s => s.Specialty.Name).ToList(),
        ServiceNames = veterinarian.ServiceOfferings
            .Select(o => o.Service.IsActive ? o.Service.Name : $"{o.Service.Name} (pasif)").ToList(),
        Availabilities = veterinarian.Availabilities.Select(a => new AvailabilityViewModel
        {
            Id = a.Id,
            DayOfWeek = a.DayOfWeek,
            StartTime = a.StartTime,
            EndTime = a.EndTime
        }).ToList()
    };

    private static Veterinarian ToEntity(VeterinarianViewModel model) => new()
    {
        User = new ApplicationUser
        {
            FirstName = model.FirstName,
            LastName = model.LastName,
            Email = model.Email,
            PhoneNumber = model.PhoneNumber
        },
        Title = model.Title,
        Bio = model.Bio,
        IsActive = model.IsActive,
        Specialties = model.SpecialtyIds.Select(id => new VeterinarianSpecialty { SpecialtyId = id }).ToList(),
        ServiceOfferings = model.ServiceIds.Select(id => new VeterinarianServiceOffering { ServiceId = id }).ToList()
    };
}
