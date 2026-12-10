using System.ComponentModel.DataAnnotations;

namespace Vetality.Web.Models.Enums;

// Appointment lifecycle (D7, transitions in D23). Stored as string in the database (D32).
// Turkish names come from [Display] through GetDisplayName() (D82, as D68); database values do not change.
public enum AppointmentStatus
{
    [Display(Name = "Bekliyor")]
    Pending,

    [Display(Name = "Onaylandı")]
    Approved,

    [Display(Name = "Reddedildi")]
    Rejected,

    [Display(Name = "Tamamlandı")]
    Completed,

    [Display(Name = "İptal")]
    Cancelled
}
