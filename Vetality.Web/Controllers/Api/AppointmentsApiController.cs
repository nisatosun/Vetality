using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetality.Web.Authorization;
using Vetality.Web.DTOs;
using Vetality.Web.Models.Enums;
using Vetality.Web.Services;
using Vetality.Web.ViewModels.Appointments;

namespace Vetality.Web.Controllers.Api;

// /api/appointments (F15–F17, D92, D95, D96). Every rule is in AppointmentService; this class only picks
// the method for the caller's role, turns the result into an HTTP answer and the entity into a DTO.
[Route("api/appointments")]
[Authorize(Roles = Roles.Admin + "," + Roles.Veteriner + "," + Roles.Uye)]
public class AppointmentsApiController(IAppointmentService appointmentService) : ApiControllerBase
{
    private const string AppointmentNotFound = "Randevu bulunamadı.";

    // GET /api/appointments?status=&from=&to= — member: own pets', veterinarian: own (inactive → empty), Admin: all.
    [HttpGet]
    public async Task<ActionResult<List<AppointmentDto>>> GetAll(
        [FromQuery] AppointmentStatus? status, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to)
    {
        var filter = new AppointmentFilter(status, from, to);
        var viewer = Viewer;
        var result = viewer switch
        {
            AppointmentViewer.Admin => await appointmentService.GetAllForAdminAsync(filter),
            AppointmentViewer.Veterinarian => await appointmentService.GetAllForVeterinarianAsync(UserId, filter),
            _ => await appointmentService.GetOwnedAsync(UserId, filter)
        };
        if (!result.Succeeded)
            return ProblemFor(result);

        return result.Value!.Select(a => AppointmentDto.FromEntity(a, viewer)).ToList();
    }

    // GET /api/appointments/{id} — the Location of a created appointment (D92). Another's → 404 (D14).
    [HttpGet("{id:int}")]
    public async Task<ActionResult<AppointmentDto>> GetById([FromRoute] int id)
    {
        var appointment = await FindAsync(id);
        return appointment is null ? NotFoundProblem(AppointmentNotFound) : appointment;
    }

    // POST /api/appointments — members only (D15); JSON only, a form post gets 415 (D88).
    [HttpPost]
    [Authorize(Roles = Roles.Uye)]
    [Consumes("application/json")]
    public async Task<ActionResult<AppointmentDto>> Create([FromBody] CreateAppointmentRequest request)
    {
        var result = await appointmentService.CreateAsync(UserId, request.PetId!.Value, request.ServiceId!.Value,
            request.VeterinarianId!.Value, request.StartTime!.Value, request.OwnerNote);
        if (!result.Succeeded)
            return ProblemFor(result);

        var created = await FindAsync(result.Value);
        if (created is null)   // deleted right after creation (Admin, D19)
            return NotFoundProblem(AppointmentNotFound);
        return CreatedAtAction(nameof(GetById), new { id = result.Value }, created);
    }

    // PATCH /api/appointments/{id}/status — the transition table decides (D23, D96); JSON only (D88).
    [HttpPatch("{id:int}/status")]
    [Consumes("application/json")]
    public async Task<ActionResult<AppointmentDto>> ChangeStatus([FromRoute] int id, [FromBody] ChangeStatusRequest request)
    {
        var status = request.Status!.Value;
        var result = Viewer switch
        {
            AppointmentViewer.Admin => await appointmentService.ChangeStatusByAdminAsync(id, status, request.RejectionReason),
            AppointmentViewer.Veterinarian => await appointmentService.ChangeStatusByVeterinarianAsync(UserId, id, status, request.RejectionReason),
            _ => await appointmentService.ChangeStatusByOwnerAsync(UserId, id, status)
        };
        if (!result.Succeeded)
            return ProblemFor(result);

        var updated = await FindAsync(id);
        return updated is null ? NotFoundProblem(AppointmentNotFound) : updated;
    }

    // The role's own details method (S8): null = missing or not visible to this user.
    private async Task<AppointmentDto?> FindAsync(int id)
    {
        var viewer = Viewer;
        var appointment = viewer switch
        {
            AppointmentViewer.Admin => await appointmentService.GetByIdForAdminAsync(id),
            AppointmentViewer.Veterinarian => await appointmentService.GetByIdForVeterinarianAsync(UserId, id),
            _ => await appointmentService.GetOwnedByIdAsync(UserId, id)
        };
        return appointment is null ? null : AppointmentDto.FromEntity(appointment, viewer);
    }
}
