using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetality.Web.Authorization;
using Vetality.Web.Services;
using Vetality.Web.ViewModels.Pets;

namespace Vetality.Web.Areas.Admin.Controllers;

// Admin sees all pets: list and details only (D66, ARCHITECTURE §3).
// No create/edit/delete/photo upload here: pets are managed by their owners (S2, D15).
// Uses the service's "ForAdmin" methods, which have no ownership check — safe only behind this role check.
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class PetsController(IPetService petService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var pets = await petService.GetAllForAdminAsync();
        return View(pets.Select(PetViewModel.FromEntity).ToList());
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var pet = await petService.GetByIdForAdminAsync(id);
        return pet is null ? NotFound() : View(PetViewModel.FromEntity(pet));
    }

    // Photos are outside wwwroot (D64); the "v" query value is only for the browser cache.
    [HttpGet]
    public async Task<IActionResult> Photo(int id)
    {
        var photo = await petService.GetPhotoForAdminAsync(id);
        return photo is null ? NotFound() : PhysicalFile(photo.FilePath, photo.ContentType);
    }
}
