using System.Data;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Vetality.Web.Data;
using Vetality.Web.Models.Entities;
using Vetality.Web.Models.Enums;

namespace Vetality.Web.Services;

public class AppointmentService(AppDbContext db) : IAppointmentService
{
    private const int SlotStepMinutes = 15;      // fixed grid (D16)
    private const int OwnerNoteMaxLength = 500;  // column length (D60)

    private const string PetNotFound = "Hayvan bulunamadı.";
    private const string ConcurrentChange = "Bu saat için aynı anda başka bir işlem yapıldı, lütfen saati yeniden seçin.";   // D71

    // Only these statuses occupy a time slot (§5.1/6); rejected/cancelled/completed ones do not.
    private static readonly AppointmentStatus[] BlockingStatuses = [AppointmentStatus.Pending, AppointmentStatus.Approved];

    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public Task<List<Service>> GetBookableServicesAsync() =>
        db.Services.AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.Name)
            .ToListAsync();

    public Task<List<Veterinarian>> GetVeterinariansForServiceAsync(int serviceId) =>
        db.Veterinarians.AsNoTracking()
            .Include(v => v.User)
            .Where(v => v.IsActive && v.ServiceOfferings.Any(o => o.ServiceId == serviceId && o.Service.IsActive))
            .OrderBy(v => v.User.FirstName).ThenBy(v => v.User.LastName)
            .ToListAsync();

    // §5.3: every 15 minutes of each availability window is a candidate; it stays if
    // [start, start + duration] passes rule 5 and rule 6a and the start is in the future.
    public async Task<ServiceResult<List<DateTime>>> GetAvailableSlotsAsync(int veterinarianId, int serviceId, DateOnly date)
    {
        var (service, error) = await CheckServiceAndVeterinarianAsync(serviceId, veterinarianId);
        if (error is not null)
            return ServiceResult<List<DateTime>>.Failure(ServiceErrorType.Validation, error);

        var slots = new List<DateTime>();
        if (date < ClinicClock.Today)
            return ServiceResult<List<DateTime>>.Success(slots);

        var day = await LoadDayScheduleAsync(veterinarianId, date.DayOfWeek);
        var dayStart = date.ToDateTime(TimeOnly.MinValue);

        // Loaded once; the overlap test below is the same formula as in FindConflictAsync (§5.1/6).
        var taken = await Blocking(dayStart, dayStart.AddDays(1))
            .Where(a => a.VeterinarianId == veterinarianId)
            .Select(a => new { a.StartTime, a.EndTime })
            .ToListAsync();

        var now = ClinicClock.Now;
        foreach (var window in day.Windows)
        {
            var windowEnd = date.ToDateTime(window.EndTime);
            for (var start = date.ToDateTime(window.StartTime); start < windowEnd; start = start.AddMinutes(SlotStepMinutes))
            {
                var end = start.AddMinutes(service!.DurationMinutes);
                if (start > now
                    && CheckWorkingTime(day, start, end) is null
                    && !taken.Any(a => start < a.EndTime && end > a.StartTime))
                    slots.Add(start);
            }
        }

        return ServiceResult<List<DateTime>>.Success(slots);
    }

    // §5.1 in order; each failure tells the member WHY.
    public async Task<ServiceResult<int>> CreateAsync(
        string ownerId, int petId, int serviceId, int veterinarianId, DateTime startTime, string? ownerNote)
    {
        // 1. Ownership first: another member's pet is always 404 (D14), whatever else is wrong.
        var pet = await db.Pets.AsNoTracking().SingleOrDefaultAsync(p => p.Id == petId && p.OwnerId == ownerId);
        if (pet is null)
            return ServiceResult<int>.Failure(ServiceErrorType.NotFound, PetNotFound);

        ownerNote = string.IsNullOrWhiteSpace(ownerNote) ? null : ownerNote.Trim();   // D60
        if (ownerNote?.Length > OwnerNoteMaxLength)
            return Invalid($"Not en fazla {OwnerNoteMaxLength} karakter olabilir.");

        // 2. Service active, veterinarian active, veterinarian offers the service.
        var (service, error) = await CheckServiceAndVeterinarianAsync(serviceId, veterinarianId);
        if (error is not null)
            return Invalid(error);

        // 3. In the future ("now" in Istanbul, D29).
        if (startTime <= ClinicClock.Now)
            return Invalid("Geçmiş bir saate randevu alınamaz.");

        // 4. End time from the service duration (F12: the duration is part of the overlap check).
        var endTime = startTime.AddMinutes(service!.DurationMinutes);

        // 5. Inside the clinic's hours and one of the veterinarian's windows (F6).
        var day = await LoadDayScheduleAsync(veterinarianId, startTime.DayOfWeek);
        error = CheckWorkingTime(day, startTime, endTime);
        if (error is not null)
            return Invalid(error);

        // 7. Snapshot of duration and price (D10); always Pending (F14).
        var appointment = new Appointment
        {
            PetId = pet.Id,
            VeterinarianId = veterinarianId,
            ServiceId = service.Id,
            StartTime = startTime,
            EndTime = endTime,
            DurationMinutes = service.DurationMinutes,
            Price = service.Price,
            Status = AppointmentStatus.Pending,
            OwnerNote = ownerNote,
            CreatedAt = DateTime.UtcNow
        };

        // 6. Overlap check and INSERT together (D71).
        return await SaveWithoutConflictAsync(appointment, pet.Name);
    }

    // ---------- helpers ----------

    // D71: the overlap check (rule 6) and the write run in ONE serializable transaction. If two requests
    // read "free" for the same slot at the same time, PostgreSQL lets only one commit; the other gets 40001.
    // Also used for editing (D19, Step 2): the appointment itself is excluded by its Id.
    private async Task<ServiceResult<int>> SaveWithoutConflictAsync(Appointment appointment, string petName)
    {
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var conflict = await FindConflictAsync(appointment, petName);
            if (conflict is not null)
                return ServiceResult<int>.Failure(ServiceErrorType.Conflict, conflict);   // dispose = rollback

            if (appointment.Id == 0)
                db.Appointments.Add(appointment);
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return ServiceResult<int>.Success(appointment.Id);
        }
        // 40001: another transaction won (D71). 23503: a referenced row was deleted meanwhile.
        catch (Exception ex) when (FindPostgresError(ex) is PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.ForeignKeyViolation)
        {
            db.ChangeTracker.Clear();   // the failed entity must not be saved by a later SaveChanges
            // The pet was deleted meanwhile → "not found" (§5.1/1). Under serializable isolation PostgreSQL
            // reports this as 40001 or 23503, so we ask the database instead of trusting the code.
            if (!await db.Pets.AnyAsync(p => p.Id == appointment.PetId))
                return ServiceResult<int>.Failure(ServiceErrorType.NotFound, PetNotFound);
            return ServiceResult<int>.Failure(ServiceErrorType.Conflict, ConcurrentChange);
        }
    }

    // The PostgreSQL error code may be nested: from Commit it comes directly, from SaveChanges inside a
    // DbUpdateException, and for "transient" errors such as 40001 EF wraps that once more.
    private static string? FindPostgresError(Exception? ex)
    {
        for (; ex is not null; ex = ex.InnerException)
            if (ex is PostgresException pg)
                return pg.SqlState;
        return null;
    }

    // Rule 6: a) same veterinarian, b) same pet (D24). Back-to-back is allowed (strict < and >).
    private async Task<string?> FindConflictAsync(Appointment appointment, string petName)
    {
        var others = Blocking(appointment.StartTime, appointment.EndTime).Where(a => a.Id != appointment.Id);

        var veterinarianClash = await others.Where(a => a.VeterinarianId == appointment.VeterinarianId)
            .OrderBy(a => a.StartTime).Select(a => new { a.StartTime, a.EndTime }).FirstOrDefaultAsync();
        if (veterinarianClash is not null)
            return $"Hekimin {Hm(veterinarianClash.StartTime)}–{Hm(veterinarianClash.EndTime)} arasında başka bir randevusu var. "
                + $"Hizmet süresi ({appointment.DurationMinutes} dk) çakışma hesabına dahildir.";

        var petClash = await others.Where(a => a.PetId == appointment.PetId)
            .OrderBy(a => a.StartTime).Select(a => new { a.StartTime, a.EndTime }).FirstOrDefaultAsync();
        if (petClash is not null)
            return $"{petName} için {Hm(petClash.StartTime)}–{Hm(petClash.EndTime)} arasında başka bir randevu var.";

        return null;
    }

    // Pending/Approved appointments overlapping [from, to): newStart < existingEnd && newEnd > existingStart.
    private IQueryable<Appointment> Blocking(DateTime from, DateTime to) =>
        db.Appointments.Where(a => BlockingStatuses.Contains(a.Status) && a.StartTime < to && a.EndTime > from);

    // Rule 2. A missing service/veterinarian gets the same message as an inactive one.
    private async Task<(Service? Service, string? Error)> CheckServiceAndVeterinarianAsync(int serviceId, int veterinarianId)
    {
        var service = await db.Services.AsNoTracking().SingleOrDefaultAsync(s => s.Id == serviceId);
        if (service is null || !service.IsActive)
            return (null, "Seçilen hizmet şu anda randevuya açık değil.");

        var veterinarian = await db.Veterinarians.AsNoTracking()
            .Where(v => v.Id == veterinarianId)
            .Select(v => new { v.IsActive, Offers = v.ServiceOfferings.Any(o => o.ServiceId == serviceId) })
            .SingleOrDefaultAsync();
        if (veterinarian is null || !veterinarian.IsActive)
            return (null, "Seçilen hekim şu anda randevu kabul etmiyor.");
        if (!veterinarian.Offers)
            return (null, "Seçilen hekim bu hizmeti vermiyor.");

        return (service, null);
    }

    private sealed record DaySchedule(DayOfWeek Day, ClinicWorkingHour? ClinicHours, List<VeterinarianAvailability> Windows);

    private async Task<DaySchedule> LoadDayScheduleAsync(int veterinarianId, DayOfWeek day)
    {
        var clinicHours = await db.ClinicWorkingHours.AsNoTracking().SingleOrDefaultAsync(h => h.DayOfWeek == day);
        var windows = await db.VeterinarianAvailabilities.AsNoTracking()
            .Where(a => a.VeterinarianId == veterinarianId && a.DayOfWeek == day)
            .OrderBy(a => a.StartTime)
            .ToListAsync();
        return new DaySchedule(day, clinicHours, windows);
    }

    // Rule 5: [start, end] entirely inside the clinic's hours AND one availability window.
    // Shared by booking and the slot list (§5.3), so the rule is written once.
    private static string? CheckWorkingTime(DaySchedule day, DateTime start, DateTime end)
    {
        var dayName = Turkish.DateTimeFormat.GetDayName(day.Day);
        if (day.ClinicHours is not { IsClosed: false, OpenTime: { } open, CloseTime: { } close })
            return $"Klinik {dayName} günleri kapalıdır.";

        var from = TimeOnly.FromDateTime(start);
        var to = TimeOnly.FromDateTime(end);
        // An appointment running past midnight cannot fit in a day's hours.
        if (end.Date != start.Date || from < open || to > close)
            return $"Randevu ({Hm(from)}–{Hm(to)}) klinik çalışma saatleri ({Hm(open)}–{Hm(close)}) dışında kalıyor.";

        if (day.Windows.Count == 0)
            return $"Hekim {dayName} günleri çalışmıyor.";
        if (!day.Windows.Any(w => w.StartTime <= from && to <= w.EndTime))
            return $"Hekim bu saatte müsait değil. {dayName} müsaitliği: "
                + string.Join(", ", day.Windows.Select(w => $"{Hm(w.StartTime)}–{Hm(w.EndTime)}")) + ".";

        return null;
    }

    private static string Hm(TimeOnly time) => time.ToString("HH:mm", CultureInfo.InvariantCulture);
    private static string Hm(DateTime time) => time.ToString("HH:mm", CultureInfo.InvariantCulture);

    private static ServiceResult<int> Invalid(string error) => ServiceResult<int>.Failure(ServiceErrorType.Validation, error);
}
