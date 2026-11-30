using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vetality.Web.Models.Entities;

namespace Vetality.Web.Data.Configurations;

// M:N join table — only a label, so both sides cascade (D20 clarification).
// History is protected by Appointment → Service/Veterinarian (Restrict), not by this table.
public class VeterinarianServiceOfferingConfiguration : IEntityTypeConfiguration<VeterinarianServiceOffering>
{
    public void Configure(EntityTypeBuilder<VeterinarianServiceOffering> builder)
    {
        builder.HasKey(o => new { o.VeterinarianId, o.ServiceId });

        builder.HasOne(o => o.Veterinarian)
            .WithMany(v => v.ServiceOfferings)
            .HasForeignKey(o => o.VeterinarianId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(o => o.Service)
            .WithMany()
            .HasForeignKey(o => o.ServiceId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
