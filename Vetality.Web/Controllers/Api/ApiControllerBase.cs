using Microsoft.AspNetCore.Mvc;
using Vetality.Web.Services;

namespace Vetality.Web.Controllers.Api;

// Base of every REST API controller (F15, F17, D89).
// [ApiController]: attribute routing only, automatic 400 for invalid input (Turkish, D91),
// and .NET 10's cookie handling gives 401/403 here instead of a login redirect (D87).
[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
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
}
