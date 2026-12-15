using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetality.Web.Authorization;
using Vetality.Web.DTOs;
using Vetality.Web.Services;

namespace Vetality.Web.Controllers.Api;

// GET /api/reports/service-summary?from=&to= — appointment count and revenue by service (F16, D25, D97).
// Admin only (ARCHITECTURE §3): a member or veterinarian gets 403 (D87).
[Route("api/reports")]
[Authorize(Roles = Roles.Admin)]
public class ReportsApiController(IAppointmentService appointmentService) : ApiControllerBase
{
    [HttpGet("service-summary")]
    public async Task<ActionResult<ServiceSummaryDto>> GetServiceSummary([FromQuery] DateOnly? from, [FromQuery] DateOnly? to)
    {
        var result = await appointmentService.GetServiceSummaryForAdminAsync(from, to);
        if (!result.Succeeded)
            return ProblemFor(result);
        return ServiceSummaryDto.FromReport(result.Value!, from, to);
    }
}
