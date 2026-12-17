using Microsoft.AspNetCore.Mvc.Rendering;
using Vetality.Web.Models.Enums;

namespace Vetality.Web.ViewModels.Appointments;

// What _AppointmentFilter draws (D111, D118). Total: number in "Tümü (5)", whatever the chosen status is.
// ShowDate: only the Veterinarian's list has a day filter. Veterinarians: only the Admin's list (D119).
public record AppointmentFilterViewModel(
    AppointmentStatus? Status, int Total, DateOnly? Date = null, bool ShowDate = false,
    int? VeterinarianId = null, List<SelectListItem>? Veterinarians = null)
{
    public bool IsActive => Status is not null || Date is not null || VeterinarianId is not null;
}
