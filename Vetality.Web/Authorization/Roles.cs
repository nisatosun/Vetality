namespace Vetality.Web.Authorization;

// The three role names of the application (S6, D17). Role names are written ONLY here;
// everywhere else uses these constants, e.g. [Authorize(Roles = Roles.Admin)].
// A typo then becomes a compile error instead of a silent authorization bug.
// Values are stored as-is in the AspNetRoles table, so they must never be renamed.
public static class Roles
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";

    // Used by the seed to create every role (Step 3).
    public static readonly string[] All = [Admin, Veteriner, Uye];
}
