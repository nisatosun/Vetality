using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vetality.Web.Models.Entities;

namespace Vetality.Web.Data.Configurations;

public class ExaminationNoteConfiguration : IEntityTypeConfiguration<ExaminationNote>
{
    public void Configure(EntityTypeBuilder<ExaminationNote> builder)
    {
        builder.Property(n => n.Diagnosis).HasMaxLength(2000);
        builder.Property(n => n.Treatment).HasMaxLength(2000);
        builder.Property(n => n.Notes).HasMaxLength(2000);
        builder.Property(n => n.CreatedAt).HasColumnType("timestamp with time zone");

        // 1:1 — HasForeignKey<ExaminationNote> makes EF create a UNIQUE index on AppointmentId,
        // so an appointment can have at most one note. Deleted with the appointment (D20).
        builder.HasOne(n => n.Appointment)
            .WithOne(a => a.ExaminationNote)
            .HasForeignKey<ExaminationNote>(n => n.AppointmentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
