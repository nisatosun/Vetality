using Vetality.Web.Services;

namespace Vetality.Web.DTOs;

public record ServiceSummaryRowDto(int ServiceId, string ServiceName, int AppointmentCount, decimal Revenue);

// Revenue report by service (F16, D97). From/To echo the filter (null = no limit).
public record ServiceSummaryDto(
    DateOnly? From, DateOnly? To, IReadOnlyList<ServiceSummaryRowDto> Rows, int TotalCount, decimal TotalRevenue)
{
    public static ServiceSummaryDto FromReport(ServiceSummaryReport report, DateOnly? from, DateOnly? to) => new(
        from, to,
        report.Rows.Select(r => new ServiceSummaryRowDto(r.ServiceId, r.ServiceName, r.AppointmentCount, r.Revenue)).ToList(),
        report.TotalCount, report.TotalRevenue);
}
