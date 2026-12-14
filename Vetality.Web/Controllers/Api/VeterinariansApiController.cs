using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetality.Web.DTOs;
using Vetality.Web.Services;

namespace Vetality.Web.Controllers.Api;

// GET /api/veterinarians?specialtyId=&serviceId= — active veterinarians, optional LINQ filters (F16, S9, D86).
[Route("api/veterinarians")]
[Authorize]
public class VeterinariansApiController(IVeterinarianService veterinarianService) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<VeterinarianDto>>> GetAll([FromQuery] int? specialtyId, [FromQuery] int? serviceId)
    {
        var veterinarians = await veterinarianService.GetActiveAsync(specialtyId, serviceId);
        return veterinarians.Select(VeterinarianDto.FromEntity).ToList();
    }
}
