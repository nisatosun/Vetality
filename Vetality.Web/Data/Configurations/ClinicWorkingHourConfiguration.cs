using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vetality.Web.Models.Entities;

namespace Vetality.Web.Data.Configurations;

// One fixed row per weekday (D38). DayOfWeek is stored as int (D39).
public class ClinicWorkingHourConfiguration : IEntityTypeConfiguration<ClinicWorkingHour>
{
    public void Configure(EntityTypeBuilder<ClinicWorkingHour> builder)
    {
        // The 7 rows come only from HasData and are never inserted at runtime,
        // so the database does not need to generate Ids.
        builder.Property(h => h.Id).ValueGeneratedNever();

        // Each day appears exactly once.
        builder.HasIndex(h => h.DayOfWeek).IsUnique();

        // Two-way rule: closed day → both hours NULL; open day → both filled and Open < Close.
        builder.ToTable(t => t.HasCheckConstraint(
            "CK_ClinicWorkingHours_OpenClose",
            "(\"IsClosed\" AND \"OpenTime\" IS NULL AND \"CloseTime\" IS NULL) OR " +
            "(NOT \"IsClosed\" AND \"OpenTime\" IS NOT NULL AND \"CloseTime\" IS NOT NULL AND \"OpenTime\" < \"CloseTime\")"));

        // Id ↔ day mapping: Id = (int)DayOfWeek + 1  →  Sunday = 1, Monday = 2 … Saturday = 7.
        // Only used for seeding; application code must look rows up by DayOfWeek, never by Id.
        // Placeholder hours (D38): written once, never changed here afterwards.
        var weekday = (Open: new TimeOnly(9, 0), Close: new TimeOnly(18, 0));
        builder.HasData(
            Closed(DayOfWeek.Sunday),
            Open(DayOfWeek.Monday, weekday.Open, weekday.Close),
            Open(DayOfWeek.Tuesday, weekday.Open, weekday.Close),
            Open(DayOfWeek.Wednesday, weekday.Open, weekday.Close),
            Open(DayOfWeek.Thursday, weekday.Open, weekday.Close),
            Open(DayOfWeek.Friday, weekday.Open, weekday.Close),
            Open(DayOfWeek.Saturday, new TimeOnly(9, 0), new TimeOnly(13, 0)));
    }

    private static ClinicWorkingHour Open(DayOfWeek day, TimeOnly open, TimeOnly close) => new()
    {
        Id = (int)day + 1,
        DayOfWeek = day,
        OpenTime = open,
        CloseTime = close,
        IsClosed = false
    };

    private static ClinicWorkingHour Closed(DayOfWeek day) => new()
    {
        Id = (int)day + 1,
        DayOfWeek = day,
        IsClosed = true
    };
}
