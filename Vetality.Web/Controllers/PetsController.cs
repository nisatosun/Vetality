using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Vetality.Web.Authorization;
using Vetality.Web.Models.Entities;
using Vetality.Web.Services;
using Vetality.Web.ViewModels.Appointments;
using Vetality.Web.ViewModels.Pets;

namespace Vetality.Web.Controllers;

// A member's own pets (F7, F8, S2). Create and Edit share the same view (Form.cshtml).
// Ownership is checked in PetService (D4); here we only pass the signed-in user's id.
[Authorize(Roles = Roles.Uye)]
public class PetsController(
    IPetService petService, IAppointmentService appointmentService, UserManager<ApplicationUser> userManager) : Controller
{
    // Read from the authentication cookie, never from the form or the URL (S8).
    // [Authorize] guarantees a signed-in user, so it is not null.
    private string UserId => userManager.GetUserId(User)!;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var pets = await petService.GetOwnedAsync(UserId);
        return View(pets.Select(PetViewModel.FromEntity).ToList());
    }

    [HttpGet]
    public async Task<IActionResult> Details([FromRoute] int id)
    {
        var pet = await petService.GetOwnedByIdAsync(UserId, id);
        return pet is null ? NotFound() : await DetailsViewAsync(pet);   // another member's pet → 404 (D14)
    }

    [HttpGet]
    public IActionResult Create() => View("Form", new PetViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PetViewModel model, IFormFile? photo)
    {
        if (!ModelState.IsValid)
            return View("Form", model);

        var result = await petService.CreateAsync(UserId, ToEntity(model), photo);
        return result.Succeeded
            ? RedirectToAction("Details", new { id = result.Value })
            : FormErrors(result, model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit([FromRoute] int id)
    {
        var pet = await petService.GetOwnedByIdAsync(UserId, id);
        return pet is null ? NotFound() : View("Form", PetViewModel.FromEntity(pet));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, PetViewModel model, IFormFile? photo)
    {
        // Another member's (or a missing) pet is 404 before any form error (D14); also gives the form its current photo.
        var pet = await petService.GetOwnedByIdAsync(UserId, id);
        if (pet is null)
            return NotFound();
        model.PhotoPath = pet.PhotoPath;

        if (!ModelState.IsValid)
            return View("Form", model);

        var result = await petService.UpdateAsync(UserId, id, ToEntity(model), photo);
        return result.Succeeded
            ? RedirectToAction("Details", new { id })
            : FormErrors(result, model);
    }

    // No confirmation page (D69). The button is on the details page.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete([FromRoute] int id)
    {
        var result = await petService.DeleteAsync(UserId, id);
        return result.Succeeded ? RedirectToAction("Index") : await DetailsErrorsAsync(id, result);
    }

    // ---------- Photo (F8, D64) ----------

    // The only way to a photo: files are outside wwwroot. Another member's pet → 404 (S8, D14).
    // The "v" query value in the <img> URL is only for the browser cache and is ignored here.
    [HttpGet]
    public async Task<IActionResult> Photo([FromRoute] int id)
    {
        var photo = await petService.GetPhotoAsync(UserId, id);
        return photo is null ? NotFound() : PhysicalFile(photo.FilePath, photo.ContentType);
    }

    // "photo" = name of the file input in the upload form (multipart/form-data).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadPhoto([FromRoute] int id, IFormFile? photo)
    {
        var result = await petService.SetPhotoAsync(UserId, id, photo);
        return result.Succeeded ? RedirectToAction("Details", new { id }) : await DetailsErrorsAsync(id, result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemovePhoto([FromRoute] int id)
    {
        var result = await petService.RemovePhotoAsync(UserId, id);
        return result.Succeeded ? RedirectToAction("Details", new { id }) : await DetailsErrorsAsync(id, result);
    }

    // Failed action started from the details page (delete, photo): NotFound → 404, otherwise the
    // details page is drawn again with the reason, as in Session 04's availability errors.
    private async Task<IActionResult> DetailsErrorsAsync(int id, ServiceResult result)
    {
        var pet = result.ErrorType == ServiceErrorType.NotFound ? null : await petService.GetOwnedByIdAsync(UserId, id);
        if (pet is null)
            return NotFound();

        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error);
        return await DetailsViewAsync(pet);
    }

    private async Task<IActionResult> DetailsViewAsync(Pet pet)
    {
        var model = PetViewModel.FromEntity(pet);
        model.Examinations = (await appointmentService.GetExaminationHistoryAsync(UserId, pet.Id))
            .Select(a => AppointmentViewModel.FromEntity(a, AppointmentViewer.Member)).ToList();
        return View("Details", model);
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
