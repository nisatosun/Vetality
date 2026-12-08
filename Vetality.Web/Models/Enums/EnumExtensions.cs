using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace Vetality.Web.Models.Enums;

public static class EnumExtensions
{
    // Species.Cat → "Kedi" (D68). Reads the [Display(Name)] written on the enum member;
    // a member without it (or an undefined value such as 99) shows its own name.
    public static string GetDisplayName(this Enum value) =>
        value.GetType().GetField(value.ToString())?.GetCustomAttribute<DisplayAttribute>()?.GetName()
            ?? value.ToString();
}
