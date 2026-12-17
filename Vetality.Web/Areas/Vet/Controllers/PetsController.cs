using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Vetality.Web.Authorization;
using Vetality.Web.Models.Entities;
using Vetality.Web.Services;
using Vetality.Web.ViewModels.Appointments;
using Vetality.Web.ViewModels.Pets;

namespace Vetality.Web.Areas.Vet.Controllers;

// Veterinarian's pet page (D27, D77), reached from the pet name on an appointment's details. No list.
// Visibility (D27) is checked by PetService on every call: a pet without a Pending/Approved/Completed
// appointment with this veterinarian — or any pet for an inactive veterinarian (D80a) — is 404 (D14).
[Area("Vet")]
[Authorize(Roles = Roles.Veteriner)]
public class PetsController(
    IPetService petService,
    IAppointmentService appointmentService,
    UserManager<ApplicationUser> userManager) : Controller
{
    private string UserId => userManager.GetUserId(User)!;

    [HttpGet]
    public async Task<IActionResult> Details([FromRoute] int id)
    {
        var access = await petService.GetByIdForVeterinarianAsync(UserId, id);
        if (access is null)
            return NotFound();

        var pet = PetViewModel.FromEntity(access.Pet);
        pet.Vaccinations.ForEach(v => v.CanEdit = v.VeterinarianId == access.VeterinarianId);   // D76: own records only

        pet.OwnerName = access.OwnerName;   // name only (D84, D121)

        var appointments = await appointmentService.GetForPetByVeterinarianAsync(UserId, id);
        return View(new VetPetDetailsViewModel
        {
            Pet = pet,
            Appointments = appointments.Select(a => AppointmentViewModel.FromEntity(a, AppointmentViewer.Veterinarian)).ToList()
        });
    }

    // Photos are outside wwwroot (D64); the "v" query value is only for the browser cache.
    [HttpGet]
    public async Task<IActionResult> Photo([FromRoute] int id)
    {
        var photo = await petService.GetPhotoForVeterinarianAsync(UserId, id);
        return photo is null ? NotFound() : PhysicalFile(photo.FilePath, photo.ContentType);
    }
}
