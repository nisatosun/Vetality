using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vetality.Web.Models.Entities;

namespace Vetality.Web.Data.Configurations;

public class VeterinarianAvailabilityConfiguration : IEntityTypeConfiguration<VeterinarianAvailability>
{
    public void Configure(EntityTypeBuilder<VeterinarianAvailability> builder)
    {
        // Child record of the veterinarian → cascade (D20 clarification).
        builder.HasOne(a => a.Veterinarian)
            .WithMany(v => v.Availabilities)
            .HasForeignKey(a => a.VeterinarianId)
            .OnDelete(DeleteBehavior.Cascade);

        // "Windows of veterinarian X on day Y" is the slot-calculation query (5.3).
        // NOT unique: several windows per day are allowed (D39).
        builder.HasIndex(a => new { a.VeterinarianId, a.DayOfWeek });
    }
}
