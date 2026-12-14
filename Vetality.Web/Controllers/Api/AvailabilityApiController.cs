using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetality.Web.DTOs;
using Vetality.Web.Services;

namespace Vetality.Web.Controllers.Api;

// GET /api/availability?serviceId=&date= — veterinarians with free times for a service on a day (F16, D93).
[Route("api/availability")]
[Authorize]
public class AvailabilityApiController(IAppointmentService appointmentService) : ApiControllerBase
{
    // Nullable + [Required]: a missing value is a 400, not 0 / 0001-01-01 (which would give "200 + empty").
    [HttpGet]
    public async Task<ActionResult<List<AvailableVeterinarianDto>>> Get(
        [FromQuery, Required(ErrorMessage = "Hizmet (serviceId) zorunludur.")] int? serviceId,
        [FromQuery, Required(ErrorMessage = "Tarih (date, yyyy-MM-dd) zorunludur.")] DateOnly? date)
    {
        var result = await appointmentService.GetAvailableVeterinariansAsync(serviceId!.Value, date!.Value);
        if (!result.Succeeded)
            return ProblemFor(result);
        return result.Value!.Select(AvailableVeterinarianDto.FromResult).ToList();
    }
}
