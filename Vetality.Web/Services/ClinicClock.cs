namespace Vetality.Web.Services;

// The clinic's clock (D29): dates are Istanbul dates, whatever time zone the server runs in.
// The one place for "today"; used by the services and by the forms' max attribute (D67).
// "Now" (Kind=Unspecified, D42) is added in Session 06.
public static class ClinicClock
{
    private static readonly TimeZoneInfo Istanbul = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    public static DateOnly Today =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Istanbul));
}
