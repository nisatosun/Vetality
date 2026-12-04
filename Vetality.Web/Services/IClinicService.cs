using Vetality.Web.Models.Entities;

namespace Vetality.Web.Services;

// Clinic information and weekly working hours (F1). Single clinic (D5): the rows come from
// the migration (D38), so there is only Get and Update — no create or delete.
public interface IClinicService
{
    Task<ClinicInfo> GetInfoAsync();

    // Seven rows, Monday first.
    Task<List<ClinicWorkingHour>> GetWorkingHoursAsync();

    Task<ServiceResult> UpdateAsync(ClinicInfo info, IReadOnlyList<ClinicWorkingHour> workingHours);
}
