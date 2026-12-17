using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Vetality.Web.Authorization;
using Vetality.Web.Models.Entities;
using Vetality.Web.Services;
using Vetality.Web.ViewModels.Pets;

namespace Vetality.Web.Areas.Admin.Controllers;

// Vaccination CRUD (F9, S2), entered by Admin from the pet's details page (D6, D65).
// Addresses: /Admin/Vaccinations/Create?petId=10, /Admin/Vaccinations/Edit/5?petId=10, Delete/5?petId=10.
// [FromQuery]/[FromRoute]: by default a form field (e.g. PetId=31 in the body) would win over the
// address; these attributes make petId and id come from the URL only (S8, overposting).
// Create and Edit share the same view (Views/Shared/VaccinationForm.cshtml, also used by the Veterinarian panel). After success → back to the pet's details.
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class VaccinationsController(
    IVaccinationService vaccinationService,
    IPetService petService,
    IVeterinarianService veterinarianService) : Controller
{
    [HttpGet]
    public Task<IActionResult> Create([FromQuery] int petId) => FormAsync(petId, new VaccinationViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([FromQuery] int petId, VaccinationViewModel model)
    {
        if (!ModelState.IsValid)
            return await FormAsync(petId, model);

        return await FormResultAsync(petId, await vaccinationService.CreateAsync(petId, model.ToEntity()), model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit([FromQuery] int petId, [FromRoute] int id)
    {
        var vaccination = await vaccinationService.GetByIdAsync(petId, id);
        return vaccination is null ? NotFound() : await FormAsync(petId, VaccinationViewModel.FromEntity(vaccination));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromQuery] int petId, [FromRoute] int id, VaccinationViewModel model)
    {
        if (!ModelState.IsValid)
            return await FormAsync(petId, model);

        return await FormResultAsync(petId, await vaccinationService.UpdateAsync(petId, id, model.ToEntity()), model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete([FromQuery] int petId, [FromRoute] int id)
    {
        var result = await vaccinationService.DeleteAsync(petId, id);
        return result.Succeeded ? PetDetails(petId) : NotFound();
    }

    // Unknown pet → 404, never an empty form. Loads the pet's name (title) and the veterinarian options:
    // active ones, plus the record's current veterinarian even if inactive, so it stays selected (D61 logic).
    private async Task<IActionResult> FormAsync(int petId, VaccinationViewModel model)
    {
        var pet = await petService.GetByIdForAdminAsync(petId);
        if (pet is null)
            return NotFound();

        ViewBag.PetId = pet.Id;
        ViewBag.PetName = pet.Name;
        ViewBag.PetKind = PetViewModel.KindOf(pet);
        ViewBag.OwnerName = $"{pet.Owner.FirstName} {pet.Owner.LastName}";
        ViewBag.Veterinarians = (await veterinarianService.GetAllAsync())
            .Where(v => v.IsActive || v.Id == model.VeterinarianId)
            .Select(v => new SelectListItem(
                $"{v.User.FirstName} {v.User.LastName}{(v.IsActive ? "" : " (pasif)")}", v.Id.ToString()))
            .ToList();
        return View("VaccinationForm", model);
    }

    // Service result → HTTP (D51): NotFound → 404, other errors → back to the form.
    private async Task<IActionResult> FormResultAsync(int petId, ServiceResult result, VaccinationViewModel model)
    {
        if (result.Succeeded)
            return PetDetails(petId);

        if (result.ErrorType == ServiceErrorType.NotFound)
            return NotFound();

        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error);
        return await FormAsync(petId, model);
    }

    private IActionResult PetDetails(int petId) => RedirectToAction("Details", "Pets", new { id = petId });
}
