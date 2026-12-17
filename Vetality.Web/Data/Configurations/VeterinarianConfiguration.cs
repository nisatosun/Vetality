using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vetality.Web.Models.Entities;

namespace Vetality.Web.Data.Configurations;

public class VeterinarianConfiguration : IEntityTypeConfiguration<Veterinarian>
{
    public void Configure(EntityTypeBuilder<Veterinarian> builder)
    {
        builder.Property(v => v.Title).HasMaxLength(100);
        builder.Property(v => v.Bio).HasMaxLength(1000);
        builder.Property(v => v.PhotoPath).HasMaxLength(260);

        // 1:1 with the Identity user: one user → at most one veterinarian profile.
        // Restrict: deleting a user must not silently delete a veterinarian with history.
        builder.HasOne(v => v.User)
            .WithOne()
            .HasForeignKey<Veterinarian>(v => v.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(v => v.UserId).IsUnique();
    }
}
