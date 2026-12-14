using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetality.Web.Authorization;
using Vetality.Web.Services;
using Vetality.Web.ViewModels.Admin;

namespace Vetality.Web.Areas.Admin.Controllers;

// Specialty CRUD (F4, D22). Create and Edit share the same view (Form.cshtml).
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class SpecialtiesController(ISpecialtyService specialtyService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var specialties = await specialtyService.GetAllAsync();
        return View(specialties.Select(s => new SpecialtyViewModel { Id = s.Id, Name = s.Name }).ToList());
    }

    [HttpGet]
    public IActionResult Create() => View("Form", new SpecialtyViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SpecialtyViewModel model)
    {
        if (!ModelState.IsValid)
            return View("Form", model);

        return FormResult(await specialtyService.CreateAsync(model.Name), model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit([FromRoute] int id)
    {
        var specialty = await specialtyService.GetByIdAsync(id);
        if (specialty is null)
            return NotFound();

        return View("Form", new SpecialtyViewModel { Id = specialty.Id, Name = specialty.Name });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, SpecialtyViewModel model)
    {
        if (!ModelState.IsValid)
            return View("Form", model);

        return FormResult(await specialtyService.UpdateAsync(id, model.Name), model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete([FromRoute] int id)
    {
        var result = await specialtyService.DeleteAsync(id);
        return result.Succeeded ? RedirectToAction("Index") : NotFound();
    }

    // Service result → HTTP (D51): success → list, NotFound → 404, other errors → back to the form.
    private IActionResult FormResult(ServiceResult result, SpecialtyViewModel model)
    {
        if (result.Succeeded)
            return RedirectToAction("Index");

        if (result.ErrorType == ServiceErrorType.NotFound)
            return NotFound();

        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error);
        return View("Form", model);
    }
}
