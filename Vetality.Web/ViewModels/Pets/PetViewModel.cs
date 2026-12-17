using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Vetality.Web.Models.Entities;
using Vetality.Web.Models.Enums;
using Vetality.Web.ViewModels.Appointments;

namespace Vetality.Web.ViewModels.Pets;

// List row, details and create/edit form (F8). Limits: D67.
// No OwnerId: the owner is always the signed-in member (overposting, S8).
public class PetViewModel
{
    public int Id { get; set; }   // 0 = new record

    [Display(Name = "Ad")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Name { get; set; } = string.Empty;

    // Nullable + [Required] (as in Session 04): "Seçin" (empty) gives the same message on both sides.
    [Display(Name = "Tür")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    public Species? Species { get; set; }

    [Display(Name = "Irk")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string? Breed { get; set; }

    // "Not in the future" is checked by the service (ClinicClock.Today) and by the form's max attribute.
    [Display(Name = "Doğum tarihi")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    public DateOnly? BirthDate { get; set; }

    [Display(Name = "Kilo (kg)")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [Range(0.01, 999.99, ErrorMessage = "{0} 0,01 ile 999,99 arasında olmalıdır.")]   // DB column: numeric(5,2)
    public decimal? WeightKg { get; set; }

    // Display only: photo file name (<guid>.jpg), used as a version in the image URL so that
    // a new photo is not taken from the browser cache. [BindNever]: never read from a form (D64).
    [BindNever]
    public string? PhotoPath { get; set; }

    // Admin screens only (D66); empty on member screens, whose queries do not load the owner.
    [BindNever]
    public string? OwnerName { get; set; }

    [BindNever]
    public string? OwnerEmail { get; set; }

    // Details pages (F9, D65): newest first, as ordered by the PetService query.
    [BindNever]
    public List<VaccinationViewModel> Vaccinations { get; set; } = [];

    // The member's details page (D119): completed appointments with an examination note, newest first.
    [BindNever]
    public List<AppointmentViewModel> Examinations { get; set; } = [];

    // "Kedi · Tekir", or "Kedi" without a breed.
    public static string KindOf(Pet pet) =>
        pet.Species.GetDisplayName() + (string.IsNullOrEmpty(pet.Breed) ? "" : $" · {pet.Breed}");

    // Entity → view model, shared by the member and Admin controllers.
    // Owner is filled only when the query loaded it (Include); otherwise pet.Owner is null.
    public static PetViewModel FromEntity(Pet pet) => new()
    {
        Id = pet.Id,
        Name = pet.Name,
        Species = pet.Species,
        Breed = pet.Breed,
        BirthDate = pet.BirthDate,
        WeightKg = pet.WeightKg,
        PhotoPath = pet.PhotoPath,
        OwnerName = pet.Owner is null ? null : $"{pet.Owner.FirstName} {pet.Owner.LastName}",
        OwnerEmail = pet.Owner?.Email,
        Vaccinations = pet.Vaccinations.Select(VaccinationViewModel.FromEntity).ToList()   // empty if not loaded
    };
}
