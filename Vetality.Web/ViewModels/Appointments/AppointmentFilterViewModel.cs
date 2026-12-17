using Vetality.Web.Models.Enums;

namespace Vetality.Web.ViewModels.Appointments;

// What _AppointmentFilter draws (D111). ShowDate: only the Veterinarian's list has a day filter.
public record AppointmentFilterViewModel(AppointmentStatus? Status, DateOnly? Date = null, bool ShowDate = false)
{
    public bool IsActive => Status is not null || Date is not null;
}
