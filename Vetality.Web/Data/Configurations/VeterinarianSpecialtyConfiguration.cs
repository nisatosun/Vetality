using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vetality.Web.Models.Entities;

namespace Vetality.Web.Data.Configurations;

// M:N join table — only a label, so both sides cascade (D20).
public class VeterinarianSpecialtyConfiguration : IEntityTypeConfiguration<VeterinarianSpecialty>
{
    public void Configure(EntityTypeBuilder<VeterinarianSpecialty> builder)
    {
        // Composite primary key: the same pair cannot be stored twice.
        builder.HasKey(vs => new { vs.VeterinarianId, vs.SpecialtyId });

        builder.HasOne(vs => vs.Veterinarian)
            .WithMany(v => v.Specialties)
            .HasForeignKey(vs => vs.VeterinarianId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(vs => vs.Specialty)
            .WithMany()
            .HasForeignKey(vs => vs.SpecialtyId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
