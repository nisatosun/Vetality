using System.ComponentModel.DataAnnotations;

namespace Vetality.Web.Models.Enums;

// Pet species. Stored as string in the database (D32), e.g. "Cat".
// [Display] = Turkish name on screen (D68): used by Html.GetEnumSelectList and GetDisplayName().
public enum Species
{
    [Display(Name = "Kedi")] Cat,
    [Display(Name = "Köpek")] Dog,
    [Display(Name = "Kuş")] Bird,
    [Display(Name = "Kemirgen")] Rodent,
    [Display(Name = "Sürüngen")] Reptile,
    [Display(Name = "Diğer")] Other
}
