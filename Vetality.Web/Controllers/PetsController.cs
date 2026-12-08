using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Vetality.Web.Authorization;
using Vetality.Web.Models.Entities;
using Vetality.Web.Services;
using Vetality.Web.ViewModels.Pets;

namespace Vetality.Web.Controllers;

// A member's own pets (F7, F8, S2). Create and Edit share the same view (Form.cshtml).
// Ownership is checked in PetService (D4); here we only pass the signed-in user's id.
[Authorize(Roles = Roles.Uye)]
public class PetsController(IPetService petService, UserManager<ApplicationUser> userManager) : Controller
{
    // Read from the authentication cookie, never from the form or the URL (S8).
    // [Authorize] guarantees a signed-in user, so it is not null.
    private string UserId => userManager.GetUserId(User)!;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var pets = await petService.GetOwnedAsync(UserId);
        return View(pets.Select(ToViewModel).ToList());
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var pet = await petService.GetOwnedByIdAsync(UserId, id);
        return pet is null ? NotFound() : View(ToViewModel(pet));   // another member's pet → 404 (D14)
    }

    [HttpGet]
    public IActionResult Create() => View("Form", new PetViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PetViewModel model)
    {
        if (!ModelState.IsValid)
            return View("Form", model);

        var result = await petService.CreateAsync(UserId, ToEntity(model));
        return result.Succeeded
            ? RedirectToAction("Details", new { id = result.Value })
            : FormErrors(result, model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var pet = await petService.GetOwnedByIdAsync(UserId, id);
        return pet is null ? NotFound() : View("Form", ToViewModel(pet));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PetViewModel model)
    {
        if (!ModelState.IsValid)
            return View("Form", model);

        var result = await petService.UpdateAsync(UserId, id, ToEntity(model));
        return result.Succeeded
            ? RedirectToAction("Details", new { id })
            : FormErrors(result, model);
    }

    // No confirmation page (D69). The button is on the details page.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await petService.DeleteAsync(UserId, id);
        if (result.Succeeded)
            return RedirectToAction("Index");
        if (result.ErrorType == ServiceErrorType.NotFound)
            return NotFound();

        // Conflict (has appointments): show the reason on the details page, as in Session 04's availability errors.
        var pet = await petService.GetOwnedByIdAsync(UserId, id);
        if (pet is null)
            return NotFound();
        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error);
        return View("Details", ToViewModel(pet));
    }

    // Service result → HTTP (D51): NotFound → 404, other errors → back to the form.
    private IActionResult FormErrors(ServiceResult result, PetViewModel model)
    {
        if (result.ErrorType == ServiceErrorType.NotFound)
            return NotFound();

        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error);
        return View("Form", model);
    }

    private static PetViewModel ToViewModel(Pet pet) => new()
    {
        Id = pet.Id,
        Name = pet.Name,
        Species = pet.Species,
        Breed = pet.Breed,
        BirthDate = pet.BirthDate,
        WeightKg = pet.WeightKg
    };

    // Called only after ModelState.IsValid: [Required] guarantees the values are not null.
    // Id and OwnerId are not copied: the service takes them from the URL and the signed-in user.
    private static Pet ToEntity(PetViewModel model) => new()
    {
        Name = model.Name,
        Species = model.Species!.Value,
        Breed = model.Breed,
        BirthDate = model.BirthDate!.Value,
        WeightKg = model.WeightKg!.Value
    };
}
