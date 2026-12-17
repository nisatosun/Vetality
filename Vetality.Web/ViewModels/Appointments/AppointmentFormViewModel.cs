using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Vetality.Web.ViewModels.Appointments;

// Member's create/edit form (F11, D19). Only the fields a member chooses (overposting):
// no owner, status, price or duration — those come from the session and the service (D10).
// Nullable + [Required]: an empty "Seçin" gives the same Turkish message on both sides (as in Session 04/05).
public class AppointmentFormViewModel
{
    // 0 = new appointment. On edit the id comes from the URL; this is only for the view.
    [BindNever]
    public int Id { get; set; }

    // On edit the pet does not change (D83): the value is not read, the name is only shown.
    [Display(Name = "Hayvan")]
    [Required(ErrorMessage = "{0} seçilmelidir.")]
    public int? PetId { get; set; }

    [BindNever]
    public string? PetName { get; set; }

    // Summary card while editing: "Pamuk (Kedi)".
    [BindNever]
    public string? PetLabel { get; set; }

    [Display(Name = "Hizmet")]
    [Required(ErrorMessage = "{0} seçilmelidir.")]
    public int? ServiceId { get; set; }

    [Display(Name = "Hekim")]
    [Required(ErrorMessage = "{0} seçilmelidir.")]
    public int? VeterinarianId { get; set; }

    // "Not in the past" in the form: min attribute (ClinicClock.Today); the service checks the full time.
    [Display(Name = "Tarih")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    public DateOnly? Date { get; set; }

    [Display(Name = "Saat")]
    [Required(ErrorMessage = "{0} seçilmelidir.")]
    public TimeOnly? Time { get; set; }

    [Display(Name = "Not")]
    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]   // DB column (D60)
    public string? OwnerNote { get; set; }

    // Drop-down options, filled by the controller; never read from the form.
    // Veterinarians and times depend on the choices above: jQuery loads them (D72).
    [BindNever] public List<SelectListItem> Pets { get; set; } = [];
    [BindNever] public List<BookingService> Services { get; set; } = [];
}

// One option of the service list; the summary card reads name, duration and price from it (D118).
public record BookingService(int Id, string Name, int DurationMinutes, decimal Price);
