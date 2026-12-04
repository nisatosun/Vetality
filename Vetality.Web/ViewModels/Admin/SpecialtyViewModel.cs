using System.ComponentModel.DataAnnotations;

namespace Vetality.Web.ViewModels.Admin;

// List row and create/edit form (F4).
public class SpecialtyViewModel
{
    public int Id { get; set; }   // 0 = new record

    [Display(Name = "Uzmanlık alanı")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]   // DB column: 100
    public string Name { get; set; } = string.Empty;
}
