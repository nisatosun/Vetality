using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vetality.Web.Models.Entities;

namespace Vetality.Web.Data.Configurations;

public class VaccinationConfiguration : IEntityTypeConfiguration<Vaccination>
{
    public void Configure(EntityTypeBuilder<Vaccination> builder)
    {
        builder.Property(v => v.VaccineName).HasMaxLength(100);
        builder.Property(v => v.Notes).HasMaxLength(1000);

        // Vaccinations belong to the pet → deleted with it (D20).
        builder.HasOne(v => v.Pet)
            .WithMany(p => p.Vaccinations)
            .HasForeignKey(v => v.PetId)
            .OnDelete(DeleteBehavior.Cascade);

        // Optional veterinarian; Restrict keeps "who vaccinated" in the record (D40).
        builder.HasOne(v => v.Veterinarian)
            .WithMany()
            .HasForeignKey(v => v.VeterinarianId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
