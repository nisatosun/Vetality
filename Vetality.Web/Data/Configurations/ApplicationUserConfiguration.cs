using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vetality.Web.Models.Entities;

namespace Vetality.Web.Data.Configurations;

// Only the fields we added; Identity's own columns are configured by base.OnModelCreating.
public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.Property(u => u.FirstName).HasMaxLength(50);
        builder.Property(u => u.LastName).HasMaxLength(50);

        // UTC audit field (D29).
        builder.Property(u => u.CreatedAt).HasColumnType("timestamp with time zone");
    }
}
