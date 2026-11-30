using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vetality.Web.Models.Entities;

namespace Vetality.Web.Data.Configurations;

public class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        // Clinic local time (D29). Npgsql accepts only Kind=Unspecified/Local here;
        // a Kind=Utc value throws on save (see D42).
        builder.Property(a => a.StartTime).HasColumnType("timestamp without time zone");
        builder.Property(a => a.EndTime).HasColumnType("timestamp without time zone");

        // UTC audit fields (D29).
        builder.Property(a => a.CreatedAt).HasColumnType("timestamp with time zone");
        builder.Property(a => a.DecidedAt).HasColumnType("timestamp with time zone");

        // Price snapshot (D10), same precision as Service.Price.
        builder.Property(a => a.Price).HasPrecision(10, 2);

        builder.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(a => a.OwnerNote).HasMaxLength(500);
        builder.Property(a => a.RejectionReason).HasMaxLength(500);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Appointments_EndAfterStart", "\"EndTime\" > \"StartTime\"");
            t.HasCheckConstraint("CK_Appointments_Price", "\"Price\" >= 0");
        });

        // History must survive: none of the referenced rows can be deleted while
        // appointments point to them (D20). Service/Veterinarian are soft-deleted instead.
        builder.HasOne(a => a.Pet)
            .WithMany(p => p.Appointments)
            .HasForeignKey(a => a.PetId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Veterinarian)
            .WithMany(v => v.Appointments)
            .HasForeignKey(a => a.VeterinarianId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Service)
            .WithMany()
            .HasForeignKey(a => a.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        // Overlap checks (5.1 step 6, D24) filter by veterinarian/pet and a time range.
        // These also serve as the FK indexes for VeterinarianId and PetId.
        builder.HasIndex(a => new { a.VeterinarianId, a.StartTime });
        builder.HasIndex(a => new { a.PetId, a.StartTime });
    }
}
