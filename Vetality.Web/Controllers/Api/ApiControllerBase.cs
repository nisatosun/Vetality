using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Vetality.Web.Authorization;
using Vetality.Web.Services;
using Vetality.Web.ViewModels.Appointments;

namespace Vetality.Web.Controllers.Api;

// Base of every REST API controller (F15, F17, D89).
// [ApiController]: attribute routing only, automatic 400 for invalid input (Turkish, D91),
// and .NET 10's cookie handling gives 401/403 here instead of a login redirect (D87).
[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    // The signed-in user's id from the authentication cookie (the same claim UserManager.GetUserId reads);
    // never from the request body or URL (S8).
    protected string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // Which role-specific service method to call (plan point 5). Not a business rule: each service method
    // checks access itself (D4). Controllers using it allow only the three roles with [Authorize(Roles)],
    // so the last branch is always a member.
    protected AppointmentViewer Viewer =>
        User.IsInRole(Roles.Admin) ? AppointmentViewer.Admin
        : User.IsInRole(Roles.Veteriner) ? AppointmentViewer.Veterinarian
        : AppointmentViewer.Member;

    // The ONLY place where a failed ServiceResult becomes an HTTP answer (D51, D89):
    // Validation → 400, NotFound → 404 (also someone else's record, D14), Conflict → 409.
    // The body is a ProblemDetails with the service's Turkish messages.
    protected ObjectResult ProblemFor(ServiceResult result)
    {
        var (status, title) = result.ErrorType switch
        {
            ServiceErrorType.NotFound => (StatusCodes.Status404NotFound, "Kayıt bulunamadı."),
            ServiceErrorType.Conflict => (StatusCodes.Status409Conflict, "İşlem şu anda yapılamıyor."),
            _ => (StatusCodes.Status400BadRequest, "Geçersiz istek.")
        };
        return Problem(detail: string.Join(" ", result.Errors), statusCode: status, title: title);
    }

    // A read method returned null (not found or not this user's, D14): the same 404 through ProblemFor.
    protected ObjectResult NotFoundProblem(string message) =>
        ProblemFor(ServiceResult.Failure(ServiceErrorType.NotFound, message));
}
