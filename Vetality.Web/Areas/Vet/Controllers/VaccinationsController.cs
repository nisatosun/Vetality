using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Vetality.Web.Authorization;
using Vetality.Web.Models.Entities;
using Vetality.Web.Services;
using Vetality.Web.ViewModels.Pets;

namespace Vetality.Web.Areas.Vet.Controllers;

// Veterinarian enters vaccinations (D65) for a pet they can see (D27); edits/deletes only own records (D76).
// Addresses as in Admin: /Vet/Vaccinations/Create?petId=10, Edit/5?petId=10, Delete/5?petId=10.
// [FromQuery]/[FromRoute]: by default a form field (e.g. PetId=31 in the body) would win over the
// address; these attributes make petId and id come from the URL only (S8, overposting).
// All checks are in PetService (D4); not visible / not own → 404, checked before any form error (D14).
[Area("Vet")]
[Authorize(Roles = Roles.Veteriner)]
public class VaccinationsController(
    IPetService petService,
    UserManager<ApplicationUser> userManager) : Controller
{
    private string UserId => userManager.GetUserId(User)!;

    [HttpGet]
    public Task<IActionResult> Create([FromQuery] int petId) => FormAsync(petId, new VaccinationViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([FromQuery] int petId, VaccinationViewModel model)
    {
        if (!ModelState.IsValid)
            return await FormAsync(petId, model);   // 404 if the pet is not visible

        var result = await petService.AddVaccinationByVeterinarianAsync(UserId, petId, model.ToEntity());
        return await FormResultAsync(petId, result, model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit([FromQuery] int petId, [FromRoute] int id)
    {
        var vaccination = await petService.GetOwnVaccinationForVeterinarianAsync(UserId, petId, id);
        return vaccination is null ? NotFound() : await FormAsync(petId, VaccinationViewModel.FromEntity(vaccination));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromQuery] int petId, [FromRoute] int id, VaccinationViewModel model)
    {
        // Another veterinarian's or another pet's record → 404 first, before any form error (D14, D76).
        if (await petService.GetOwnVaccinationForVeterinarianAsync(UserId, petId, id) is null)
            return NotFound();

        if (!ModelState.IsValid)
            return await FormAsync(petId, model);

        var result = await petService.UpdateVaccinationByVeterinarianAsync(UserId, petId, id, model.ToEntity());
        return await FormResultAsync(petId, result, model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete([FromQuery] int petId, [FromRoute] int id)
    {
        var result = await petService.DeleteVaccinationByVeterinarianAsync(UserId, petId, id);
        return result.Succeeded ? PetDetails(petId) : NotFound();
    }

    // Same shared form as Admin, without the veterinarian choice: the record is always this veterinarian's (D76).
    private async Task<IActionResult> FormAsync(int petId, VaccinationViewModel model)
    {
        var access = await petService.GetByIdForVeterinarianAsync(UserId, petId);
        if (access is null)
            return NotFound();

        ViewBag.PetId = access.Pet.Id;
        ViewBag.PetName = access.Pet.Name;
        ViewBag.PetKind = PetViewModel.KindOf(access.Pet);
        ViewBag.OwnerName = access.OwnerName;   // name only (D84, D121)
        ViewBag.VeterinarianName = access.VeterinarianName;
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
