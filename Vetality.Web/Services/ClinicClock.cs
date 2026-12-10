namespace Vetality.Web.Services;

// The clinic's clock (D29): dates are Istanbul dates, whatever time zone the server runs in.
// The one place for "today"; used by the services and by the forms' max attribute (D67).
public static class ClinicClock
{
    private static readonly TimeZoneInfo Istanbul = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    // Istanbul wall-clock time with Kind=Unspecified (D42): it is compared with Appointment.StartTime,
    // a "timestamp without time zone" column, which rejects Kind=Utc values.
    public static DateTime Now =>
        DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Istanbul), DateTimeKind.Unspecified);

    public static DateOnly Today => DateOnly.FromDateTime(Now);

    // A UTC audit time (CreatedAt, DecidedAt — timestamptz, D29) shown as clinic time.
    public static DateTime ToClinicTime(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Istanbul);

    // The reverse: a clinic time → UTC, for audit times of records written with a past date
    // (demo Completed appointments, D79).
    public static DateTime ToUtc(DateTime clinicTime) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(clinicTime, DateTimeKind.Unspecified), Istanbul);
}
