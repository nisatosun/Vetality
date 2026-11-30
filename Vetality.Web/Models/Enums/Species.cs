namespace Vetality.Web.Models.Enums;

// Pet species. Stored as string in the database (D32), e.g. "Cat".
// Turkish display names (Kedi, Köpek ...) are added in the UI sessions.
public enum Species
{
    Cat,
    Dog,
    Bird,
    Rodent,
    Reptile,
    Other
}
