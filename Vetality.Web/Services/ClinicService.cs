using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Vetality.Web.Data;
using Vetality.Web.Models.Entities;

namespace Vetality.Web.Services;

public class ClinicService(AppDbContext db) : IClinicService
{
    public Task<ClinicInfo> GetInfoAsync() =>
        db.ClinicInfos.AsNoTracking().SingleAsync();

    // .NET's DayOfWeek starts with Sunday = 0; (day + 6) % 7 makes Monday 0 and Sunday 6.
    public Task<List<ClinicWorkingHour>> GetWorkingHoursAsync() =>
        db.ClinicWorkingHours.AsNoTracking()
            .OrderBy(h => ((int)h.DayOfWeek + 6) % 7)
            .ToListAsync();

    public async Task<ServiceResult> UpdateAsync(ClinicInfo info, IReadOnlyList<ClinicWorkingHour> workingHours)
    {
        var errors = workingHours.Select(GetHoursError).OfType<string>().ToArray();
        if (errors.Length > 0)
            return ServiceResult.Failure(ServiceErrorType.Validation, errors);

        // Load the existing rows and copy only the editable fields; Ids never change.
        // Texts are stored without leading/trailing spaces (D60); only Description may be null.
        var currentInfo = await db.ClinicInfos.SingleAsync();
        currentInfo.Name = info.Name.Trim();
        currentInfo.Address = info.Address.Trim();
        currentInfo.Phone = info.Phone.Trim();
        currentInfo.Email = info.Email.Trim();
        currentInfo.Description = info.Description?.Trim();

        foreach (var current in await db.ClinicWorkingHours.ToListAsync())
        {
            // Matched by DayOfWeek, not by Id (D43).
            var updated = workingHours.FirstOrDefault(h => h.DayOfWeek == current.DayOfWeek);
            if (updated is null)
                continue;

            current.IsClosed = updated.IsClosed;
            current.OpenTime = updated.OpenTime;
            current.CloseTime = updated.CloseTime;
        }

        // One SaveChanges = one transaction: information and hours are saved together.
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    // Same two-way rule as the CHECK constraint (D43), only to give an understandable message.
    private static string? GetHoursError(ClinicWorkingHour hours)
    {
        var day = CultureInfo.CurrentCulture.DateTimeFormat.GetDayName(hours.DayOfWeek);

        if (hours.IsClosed)
            return hours.OpenTime is null && hours.CloseTime is null
                ? null
                : $"{day}: kapalı gün için saat girilemez.";

        if (hours.OpenTime is null || hours.CloseTime is null)
            return $"{day}: açılış ve kapanış saati zorunludur.";

        return hours.OpenTime < hours.CloseTime
            ? null
            : $"{day}: açılış saati kapanış saatinden önce olmalıdır.";
    }
}
