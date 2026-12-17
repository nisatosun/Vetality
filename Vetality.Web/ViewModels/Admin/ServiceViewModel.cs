using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Vetality.Web.ViewModels.Admin;

// List row and create/edit form (F2). Limits: D60.
public class ServiceViewModel
{
    public int Id { get; set; }   // 0 = new record

    [Display(Name = "Hizmet adı")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Açıklama")]
    [StringLength(1000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string? Description { get; set; }

    // Nullable + [Required]: an empty box becomes null, so the browser and the server
    // show the same "zorunludur" message (a plain int/decimal cannot be empty).
    [Display(Name = "Süre (dk)")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [Range(5, 480, ErrorMessage = "{0} {1} ile {2} arasında olmalıdır.")]
    public int? DurationMinutes { get; set; }

    [Display(Name = "Ücret (₺)")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [Range(0, 99999999.99, ErrorMessage = "{0} 0 ile 99.999.999,99 arasında olmalıdır.")]   // DB column: numeric(10,2)
    public decimal? Price { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

    // Active veterinarians who offer it; list only.
    [BindNever]
    public int VeterinarianCount { get; set; }
}
