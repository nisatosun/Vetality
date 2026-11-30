using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vetality.Web.Models.Entities;

namespace Vetality.Web.Data.Configurations;

public class ServiceConfiguration : IEntityTypeConfiguration<Service>
{
    public void Configure(EntityTypeBuilder<Service> builder)
    {
        builder.Property(s => s.Name).HasMaxLength(100);
        builder.Property(s => s.Description).HasMaxLength(1000);

        // numeric(10,2): exact decimal (no floating-point rounding), up to 99,999,999.99.
        builder.Property(s => s.Price).HasPrecision(10, 2);

        builder.ToTable(t => t.HasCheckConstraint("CK_Services_Price", "\"Price\" >= 0"));
    }
}
