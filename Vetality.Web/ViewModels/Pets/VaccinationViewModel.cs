using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Vetality.Web.Models.Entities;

namespace Vetality.Web.ViewModels.Pets;

// Vaccination table row and the Admin / Veterinarian create/edit form (F9). Limits: D67.
// No PetId: the pet comes from the URL (petId), never from the form.
public class VaccinationViewModel
{
    public int Id { get; set; }   // 0 = new record

    [Display(Name = "Aşı adı")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string VaccineName { get; set; } = string.Empty;

    // "Not in the future" → service (ClinicClock.Today) + the form's max attribute.
    [Display(Name = "Yapılış tarihi")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    public DateOnly? AdministeredDate { get; set; }

    // "After the administered date" compares two fields → checked only on the server (D67).
    [Display(Name = "Sonraki doz tarihi")]
    public DateOnly? NextDoseDate { get; set; }

    // null = "Başka klinik / belirtilmemiş" (D40).
    [Display(Name = "Hekim")]
    public int? VeterinarianId { get; set; }

    [Display(Name = "Not")]
    [StringLength(1000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string? Notes { get; set; }

    // Display only.
    [BindNever]
    public string? VeterinarianName { get; set; }

    // Table row buttons: Admin → every row; Veterinarian → only their own records (D76); member → none.
    [BindNever]
    public bool CanEdit { get; set; }

    // Form → entity, after ModelState.IsValid ([Required] guarantees AdministeredDate).
    // Id and PetId are not copied: the service takes them from the URL.
    public Vaccination ToEntity() => new()
    {
        VaccineName = VaccineName,
        AdministeredDate = AdministeredDate!.Value,
        NextDoseDate = NextDoseDate,
        VeterinarianId = VeterinarianId,
        Notes = Notes
    };

    // Veterinarian name is filled when the query loaded Veterinarian.User (PetService details).
    public static VaccinationViewModel FromEntity(Vaccination vaccination) => new()
    {
        Id = vaccination.Id,
        VaccineName = vaccination.VaccineName,
        AdministeredDate = vaccination.AdministeredDate,
        NextDoseDate = vaccination.NextDoseDate,
        VeterinarianId = vaccination.VeterinarianId,
        Notes = vaccination.Notes,
        VeterinarianName = vaccination.Veterinarian?.User is { } user ? $"{user.FirstName} {user.LastName}" : null
    };
}
