using Microsoft.AspNetCore.Mvc;
using Vetality.Web.DTOs;
using Vetality.Web.Services;

namespace Vetality.Web.Controllers.Api;

// GET /api/services — open to everyone (ARCHITECTURE §7): the active services, so a client
// knows which serviceId to send to /api/availability (D86).
[Route("api/services")]
public class ServicesApiController(IAppointmentService appointmentService) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<ServiceDto>>> GetAll()
    {
        var services = await appointmentService.GetBookableServicesAsync();
        return services.Select(ServiceDto.FromEntity).ToList();
    }
}
