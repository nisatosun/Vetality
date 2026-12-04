using Microsoft.EntityFrameworkCore;
using Vetality.Web.Models.Entities;

namespace Vetality.Web.Data.Seed;

// Initial specialties (F4 examples), in every environment (D55).
public static class SpecialtySeeder
{
    private static readonly string[] Names = ["Küçük Hayvan", "Egzotik Hayvan", "Cerrahi", "Dermatoloji"];

    public static async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();

        // Only into an empty table: a specialty deleted by the admin must not come back on restart.
        if (await db.Specialties.AnyAsync())
            return;

        db.Specialties.AddRange(Names.Select(name => new Specialty { Name = name }));
        await db.SaveChangesAsync();
    }
}
