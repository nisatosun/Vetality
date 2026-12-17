using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetality.Web.Authorization;
using Vetality.Web.Models.Entities;
using Vetality.Web.Services;
using Vetality.Web.ViewModels.Admin;

namespace Vetality.Web.Areas.Admin.Controllers;

// Service CRUD (F2, S2). Create and Edit share the same view (Form.cshtml).
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class ServicesController(IServiceCatalogService serviceCatalogService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var services = await serviceCatalogService.GetAllAsync();
        var counts = await serviceCatalogService.GetVeterinarianCountsAsync();
        return View(services.Select(s =>
        {
            var row = ToViewModel(s);
            row.VeterinarianCount = counts.GetValueOrDefault(s.Id);
            return row;
        }).ToList());
    }

    [HttpGet]
    public IActionResult Create() => View("Form", new ServiceViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ServiceViewModel model)
    {
        if (!ModelState.IsValid)
            return View("Form", model);

        return FormResult(await serviceCatalogService.CreateAsync(ToEntity(model)), model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit([FromRoute] int id)
    {
        var service = await serviceCatalogService.GetByIdAsync(id);
        return service is null ? NotFound() : View("Form", ToViewModel(service));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, ServiceViewModel model)
    {
        if (!ModelState.IsValid)
            return View("Form", model);

        return FormResult(await serviceCatalogService.UpdateAsync(id, ToEntity(model)), model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete([FromRoute] int id)
    {
        var result = await serviceCatalogService.DeleteAsync(id);
        return result.Succeeded ? RedirectToAction("Index") : NotFound();
    }

    // "Pasife Al" / "Aktifleştir" (D119).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetActive([FromRoute] int id, [FromQuery] bool isActive)
    {
        var result = await serviceCatalogService.SetActiveAsync(id, isActive);
        return result.Succeeded ? RedirectToAction("Index") : NotFound();
    }

    // Service result → HTTP (D51): success → list, NotFound → 404, other errors → back to the form.
    private IActionResult FormResult(ServiceResult result, ServiceViewModel model)
    {
        if (result.Succeeded)
            return RedirectToAction("Index");

        if (result.ErrorType == ServiceErrorType.NotFound)
            return NotFound();

        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error);
        return View("Form", model);
    }

    private static ServiceViewModel ToViewModel(Service service) => new()
    {
        Id = service.Id,
        Name = service.Name,
        Description = service.Description,
        DurationMinutes = service.DurationMinutes,
        Price = service.Price,
        IsActive = service.IsActive
    };

    // Called only after ModelState.IsValid: [Required] guarantees the two values are not null.
    // Id is not copied: the database generates it, and Edit uses the id in the URL.
    private static Service ToEntity(ServiceViewModel model) => new()
    {
        Name = model.Name,
        Description = model.Description,
        DurationMinutes = model.DurationMinutes!.Value,
        Price = model.Price!.Value,
        IsActive = model.IsActive
    };
}
