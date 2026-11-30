using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vetality.Web.Models.Entities;

namespace Vetality.Web.Data.Configurations;

public class PetConfiguration : IEntityTypeConfiguration<Pet>
{
    public void Configure(EntityTypeBuilder<Pet> builder)
    {
        builder.Property(p => p.Name).HasMaxLength(50);
        builder.Property(p => p.Breed).HasMaxLength(100);
        builder.Property(p => p.PhotoPath).HasMaxLength(260);

        // Enum as readable text, e.g. "Cat" (D32).
        builder.Property(p => p.Species).HasConversion<string>().HasMaxLength(20);

        // numeric(5,2): up to 999.99 kg with 10 g resolution — enough for clinic species.
        builder.Property(p => p.WeightKg).HasPrecision(5, 2);

        // Owner: Restrict — deleting a user must not silently delete pets with medical history.
        builder.HasOne(p => p.Owner)
            .WithMany()
            .HasForeignKey(p => p.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
