using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetality.Web.Authorization;
using Vetality.Web.DTOs;
using Vetality.Web.Services;
using Vetality.Web.ViewModels.Appointments;

namespace Vetality.Web.Controllers.Api;

// GET /api/pets/{id}/vaccinations — history + upcoming doses (F9, F16, D94).
// Access comes from the existing PetService methods: owner (S8), veterinarian (D27, inactive → not found, D80),
// Admin (D66). Anything else is 404 (D14).
[Route("api/pets")]
[Authorize(Roles = Roles.Admin + "," + Roles.Veteriner + "," + Roles.Uye)]
public class PetsApiController(IPetService petService, IVaccinationService vaccinationService) : ApiControllerBase
{
    [HttpGet("{id:int}/vaccinations")]
    public async Task<ActionResult<VaccinationScheduleDto>> GetVaccinations([FromRoute] int id)
    {
        var pet = Viewer switch
        {
            AppointmentViewer.Admin => await petService.GetByIdForAdminAsync(id),
            AppointmentViewer.Veterinarian => (await petService.GetByIdForVeterinarianAsync(UserId, id))?.Pet,
            _ => await petService.GetOwnedByIdAsync(UserId, id)
        };
        if (pet is null)
            return NotFoundProblem("Hayvan bulunamadı.");

        return VaccinationScheduleDto.FromSchedule(pet, vaccinationService.BuildSchedule(pet.Vaccinations));
    }
}
