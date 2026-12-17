using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetality.Web.Authorization;
using Vetality.Web.Models.Entities;
using Vetality.Web.Services;
using Vetality.Web.ViewModels;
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
    public async Task<IActionResult> Create(VeterinarianCreateViewModel model, IFormFile? photo)
    {
        if (!ModelState.IsValid)
            return await FormAsync(model);

        return await FormResultAsync(await veterinarianService.CreateAsync(ToEntity(model), model.Password, photo), model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit([FromRoute] int id)
    {
        var veterinarian = await veterinarianService.GetByIdAsync(id);
        return veterinarian is null ? NotFound() : await FormAsync(ToViewModel(veterinarian));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, VeterinarianViewModel model, IFormFile? photo)
    {
        if (!ModelState.IsValid)
            return await FormAsync(model);

        return await FormResultAsync(await veterinarianService.UpdateAsync(id, ToEntity(model), photo), model);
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

    // ---------- services (F5, D119) ----------

    [HttpGet]
    public async Task<IActionResult> Services([FromRoute] int id)
    {
        var veterinarian = await veterinarianService.GetByIdAsync(id);
        if (veterinarian is null)
            return NotFound();

        return View(new VeterinarianServicesViewModel
        {
            VeterinarianId = id,
            VeterinarianName = VeterinarianName.Short(veterinarian),
            Specialties = string.Join(", ", veterinarian.Specialties.Select(s => s.Specialty.Name)),
            ServiceIds = veterinarian.ServiceOfferings.Select(o => o.ServiceId).ToList(),
            Services = (await serviceCatalogService.GetAllAsync()).Where(s => s.IsActive)
                .Select(s => new ServiceViewModel { Id = s.Id, Name = s.Name, DurationMinutes = s.DurationMinutes, Price = s.Price }).ToList()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Services([FromRoute] int id, VeterinarianServicesViewModel model)
    {
        var result = await veterinarianService.UpdateServicesAsync(id, model.ServiceIds);
        if (!result.Succeeded)
            return NotFound();

        TempData["Success"] = "Hizmet atamaları kaydedildi.";
        return RedirectToAction("Index");
    }

    // Profile photo (D119); outside wwwroot as pet photos (D64). "v" in the address is only for the browser cache.
    [HttpGet]
    public async Task<IActionResult> Photo([FromRoute] int id)
    {
        var photo = await veterinarianService.GetPhotoAsync(id);
        return photo is null ? NotFound() : PhysicalFile(photo.FilePath, photo.ContentType);
    }

    // Loads the checkbox options, then shows the view named after the current action (Create or Edit).
    private async Task<IActionResult> FormAsync(VeterinarianViewModel model)
    {
        ViewBag.Specialties = await specialtyService.GetAllAsync();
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
        PhotoPath = veterinarian.PhotoPath,
        ShortName = VeterinarianName.Short(veterinarian),
        ServiceCount = veterinarian.ServiceOfferings.Count(o => o.Service.IsActive),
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
        Specialties = model.SpecialtyIds.Select(id => new VeterinarianSpecialty { SpecialtyId = id }).ToList()
    };
}
