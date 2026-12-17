using Vetality.Web.Models.Entities;

namespace Vetality.Web.ViewModels;

// "Veteriner Hekim" + "Zeynep Demir" → "Vet. Hek. Zeynep Demir": the short form used on cards, tables and the menu.
public static class VeterinarianName
{
    public static string Short(Veterinarian veterinarian)
    {
        var title = veterinarian.Title.Replace("Uzman", "Uzm.").Replace("Veteriner", "Vet.").Replace("Hekim", "Hek.");
        return $"{title} {veterinarian.User.FirstName} {veterinarian.User.LastName}";
    }
}
