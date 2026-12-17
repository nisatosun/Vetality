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
    private const int RejectionReasonMaxLength = 500;
    private const int ExaminationNoteMaxLength = 2000;   // column length of all three fields (D60)

    private const string PetNotFound = "Hayvan bulunamadı.";
    private const string AppointmentNotFound = "Randevu bulunamadı.";
    private const string OnlyPendingEditable = "Yalnızca Bekliyor durumundaki randevular düzenlenebilir.";
    private const string StatusChanged = "Randevunun durumu az önce değişti, sayfayı yenileyin.";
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
            .Include(v => v.Specialties).ThenInclude(s => s.Specialty)
            .Where(v => v.IsActive && v.ServiceOfferings.Any(o => o.ServiceId == serviceId && o.Service.IsActive))
            .OrderBy(v => v.User.FirstName).ThenBy(v => v.User.LastName)
            .ToListAsync();

    // ---------- member: list and details (S8) ----------

    // Appointments of the member's own pets only; another member's never appear (S8).
    private IQueryable<Appointment> OwnedQuery(string ownerId) =>
        WithDetails(db.Appointments.AsNoTracking()).Where(a => a.Pet.OwnerId == ownerId);

    public Task<List<Appointment>> GetOwnedAsync(string ownerId) =>
        OwnedQuery(ownerId).OrderByDescending(a => a.StartTime).ToListAsync();

    public Task<ServiceResult<List<Appointment>>> GetOwnedAsync(string ownerId, AppointmentFilter filter) =>
        FilteredListAsync(OwnedQuery(ownerId), filter);

    // Id AND owner in one query: another member's appointment is "not found" (D14).
    public Task<Appointment?> GetOwnedByIdAsync(string ownerId, int id) =>
        WithDetails(db.Appointments.AsNoTracking())
            .SingleOrDefaultAsync(a => a.Id == id && a.Pet.OwnerId == ownerId);

    // Examination history on the pet page (D119): the member's own pet only (S8), completed appointments with a note (F10).
    public Task<List<Appointment>> GetExaminationHistoryAsync(string ownerId, int petId) =>
        OwnedQuery(ownerId)
            .Where(a => a.PetId == petId && a.Status == AppointmentStatus.Completed && a.ExaminationNote != null)
            .OrderByDescending(a => a.StartTime)
            .ToListAsync();

    public bool CanOwnerEdit(Appointment appointment) => appointment.Status == AppointmentStatus.Pending;   // D19

    public bool CanOwnerCancel(Appointment appointment) =>
        CheckTransition(appointment, AppointmentStatus.Cancelled, Actor.Owner) is null;

    // ---------- free times (§5.3) ----------

    public async Task<ServiceResult<List<DateTime>>> GetAvailableSlotsAsync(int veterinarianId, int serviceId, DateOnly date) =>
        OnlyFree(await GetSlotsAsync(veterinarianId, serviceId, date, excludeAppointmentId: 0));

    // The booking form (D118) also shows the taken times, as disabled buttons.
    public async Task<ServiceResult<List<DaySlot>>> GetDaySlotsAsync(
        string ownerId, int? appointmentId, int veterinarianId, int serviceId, DateOnly date)
    {
        if (appointmentId is { } id && !await IsOwnPendingAsync(ownerId, id))
            return ServiceResult<List<DaySlot>>.Failure(ServiceErrorType.NotFound, AppointmentNotFound);

        return await GetSlotsAsync(veterinarianId, serviceId, date, appointmentId ?? 0);
    }

    private static ServiceResult<List<DateTime>> OnlyFree(ServiceResult<List<DaySlot>> slots) => slots.Succeeded
        ? ServiceResult<List<DateTime>>.Success(slots.Value!.Where(s => s.IsFree).Select(s => s.Start).ToList())
        : ServiceResult<List<DateTime>>.Failure(slots.ErrorType!.Value, [.. slots.Errors]);

    // D93: no rule of its own. The service check is rule 2's own (CheckServiceAsync), so a missing or inactive
    // service gives the same Validation message even when no veterinarian offers it; the free times of each
    // veterinarian come from GetAvailableSlotsAsync, unchanged.
    public async Task<ServiceResult<List<VeterinarianSlots>>> GetAvailableVeterinariansAsync(int serviceId, DateOnly date)
    {
        var (_, error) = await CheckServiceAsync(serviceId);
        if (error is not null)
            return ServiceResult<List<VeterinarianSlots>>.Failure(ServiceErrorType.Validation, error);

        var result = new List<VeterinarianSlots>();
        foreach (var veterinarian in await GetVeterinariansForServiceAsync(serviceId))
        {
            var slots = await GetAvailableSlotsAsync(veterinarian.Id, serviceId, date);
            if (!slots.Succeeded)   // e.g. deactivated meanwhile: same answer as GetAvailableSlotsAsync
                return ServiceResult<List<VeterinarianSlots>>.Failure(slots.ErrorType!.Value, [.. slots.Errors]);
            if (slots.Value!.Count > 0)
                result.Add(new VeterinarianSlots(veterinarian, slots.Value));
        }
        return ServiceResult<List<VeterinarianSlots>>.Success(result);
    }

    // While editing, the appointment's own time is shown as free (D19). Only for the member's own
    // Pending appointment: otherwise any id would reveal when someone else's appointment is (S8).
    public async Task<ServiceResult<List<DateTime>>> GetAvailableSlotsForEditAsync(
        string ownerId, int appointmentId, int veterinarianId, int serviceId, DateOnly date)
    {
        if (!await IsOwnPendingAsync(ownerId, appointmentId))
            return ServiceResult<List<DateTime>>.Failure(ServiceErrorType.NotFound, AppointmentNotFound);

        return OnlyFree(await GetSlotsAsync(veterinarianId, serviceId, date, appointmentId));
    }

    private Task<bool> IsOwnPendingAsync(string ownerId, int appointmentId) =>
        db.Appointments.AnyAsync(a => a.Id == appointmentId && a.Pet.OwnerId == ownerId
                                      && a.Status == AppointmentStatus.Pending);

    // Every 15 minutes of each availability window is a candidate; it stays if [start, start + duration] passes
    // rule 5, and it is free if it also passes rule 6a and the start is in the future.
    private async Task<ServiceResult<List<DaySlot>>> GetSlotsAsync(int veterinarianId, int serviceId, DateOnly date, int excludeAppointmentId)
    {
        var (service, error) = await CheckServiceAndVeterinarianAsync(serviceId, veterinarianId);
        if (error is not null)
            return ServiceResult<List<DaySlot>>.Failure(ServiceErrorType.Validation, error);

        var slots = new List<DaySlot>();
        if (date < ClinicClock.Today)
            return ServiceResult<List<DaySlot>>.Success(slots);

        var day = await LoadDayScheduleAsync(veterinarianId, date.DayOfWeek);
        var dayStart = date.ToDateTime(TimeOnly.MinValue);

        // Loaded once; the overlap test below is the same formula as in FindConflictAsync (§5.1/6).
        var taken = await Blocking(dayStart, EndOfDay(date))
            .Where(a => a.VeterinarianId == veterinarianId && a.Id != excludeAppointmentId)
            .Select(a => new { a.StartTime, a.EndTime })
            .ToListAsync();

        var now = ClinicClock.Now;
        foreach (var window in day.Windows)
        {
            var windowEnd = date.ToDateTime(window.EndTime);
            for (var start = date.ToDateTime(window.StartTime); start < windowEnd; start = start.AddMinutes(SlotStepMinutes))
            {
                var end = start.AddMinutes(service!.DurationMinutes);
                if (CheckWorkingTime(day, start, end) is null)
                    slots.Add(new DaySlot(start,
                        IsFree: start > now && !taken.Any(a => start < a.EndTime && end > a.StartTime)));
            }
        }

        return ServiceResult<List<DaySlot>>.Success(slots);
    }

    // ---------- create and edit (§5.1) ----------

    // §5.1 in order; each failure tells the member WHY.
    public async Task<ServiceResult<int>> CreateAsync(
        string ownerId, int petId, int serviceId, int veterinarianId, DateTime startTime, string? ownerNote)
    {
        // 1. Ownership first: another member's pet is always 404 (D14), whatever else is wrong.
        var pet = await db.Pets.AsNoTracking().SingleOrDefaultAsync(p => p.Id == petId && p.OwnerId == ownerId);
        if (pet is null)
            return ServiceResult<int>.Failure(ServiceErrorType.NotFound, PetNotFound);

        var (booking, failure) = await CheckBookingAsync(serviceId, veterinarianId, startTime, ownerNote);
        if (failure is not null)
            return failure;

        // 7. Always Pending (F14).
        var appointment = new Appointment
        {
            PetId = pet.Id,
            Status = AppointmentStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };
        Apply(booking!, appointment);

        // 6. Overlap check and INSERT together (D71).
        return await SaveWithoutConflictAsync(appointment, pet.Name);
    }

    // D19, D83: same rules again; the pet does not change; the appointment itself is not a conflict.
    public async Task<ServiceResult> UpdateAsync(
        string ownerId, int id, int serviceId, int veterinarianId, DateTime startTime, string? ownerNote)
    {
        // 1. The member's own appointment (through the pet's owner), else 404 (D14).
        var appointment = await db.Appointments.Include(a => a.Pet)
            .SingleOrDefaultAsync(a => a.Id == id && a.Pet.OwnerId == ownerId);
        if (appointment is null)
            return ServiceResult.Failure(ServiceErrorType.NotFound, AppointmentNotFound);

        // Approved/decided appointments are not changed (D19). Checked again inside the transaction (D83).
        if (!CanOwnerEdit(appointment))
            return ServiceResult.Failure(ServiceErrorType.Conflict, OnlyPendingEditable);

        var (booking, failure) = await CheckBookingAsync(serviceId, veterinarianId, startTime, ownerNote);
        if (failure is not null)
            return failure;

        Apply(booking!, appointment);   // snapshot refreshed from the current service (D83)
        return await SaveWithoutConflictAsync(appointment, appointment.Pet.Name);
    }

    // §5.1 rules after ownership, shared by create and edit: time kind, note length, 2, 3, 4, 5.
    private async Task<(Booking? Booking, ServiceResult<int>? Failure)> CheckBookingAsync(
        int serviceId, int veterinarianId, DateTime startTime, string? ownerNote)
    {
        // D90, D42: only clinic local time (Kind=Unspecified). A value sent with "Z" (Utc) or an offset (Local)
        // is refused, never converted silently. The MVC form always gives Unspecified (date + time fields).
        if (startTime.Kind != DateTimeKind.Unspecified)
            return (null, Invalid("Saat, saat dilimi bilgisi olmadan klinik saatiyle gönderilmelidir."));

        ownerNote = string.IsNullOrWhiteSpace(ownerNote) ? null : ownerNote.Trim();   // D60
        if (ownerNote?.Length > OwnerNoteMaxLength)
            return (null, Invalid($"Not en fazla {OwnerNoteMaxLength} karakter olabilir."));

        // 2. Service active, veterinarian active, veterinarian offers the service.
        var (service, error) = await CheckServiceAndVeterinarianAsync(serviceId, veterinarianId);
        if (error is not null)
            return (null, Invalid(error));

        // 3. In the future ("now" in Istanbul, D29).
        if (startTime <= ClinicClock.Now)
            return (null, Invalid("Geçmiş bir saate randevu alınamaz."));

        // 4. End time from the service duration (F12: the duration is part of the overlap check).
        var endTime = startTime.AddMinutes(service!.DurationMinutes);

        // 5. Inside the clinic's hours and one of the veterinarian's windows (F6).
        var day = await LoadDayScheduleAsync(veterinarianId, startTime.DayOfWeek);
        error = CheckWorkingTime(day, startTime, endTime);
        if (error is not null)
            return (null, Invalid(error));

        return (new Booking(service, veterinarianId, startTime, endTime, ownerNote), null);
    }

    private sealed record Booking(Service Service, int VeterinarianId, DateTime StartTime, DateTime EndTime, string? OwnerNote);

    // 7. Snapshot of duration and price from the service (D10, D83).
    private static void Apply(Booking booking, Appointment appointment)
    {
        appointment.ServiceId = booking.Service.Id;
        appointment.VeterinarianId = booking.VeterinarianId;
        appointment.StartTime = booking.StartTime;
        appointment.EndTime = booking.EndTime;
        appointment.DurationMinutes = booking.Service.DurationMinutes;
        appointment.Price = booking.Service.Price;
        appointment.OwnerNote = booking.OwnerNote;
    }

    // ---------- status changes (§5.2, D23) — the only place ----------

    private enum Actor { Owner, Veterinarian, Admin }

    // Allowed transitions (§5.2, D23): one row per actor, with an optional condition that returns
    // the reason when it fails. Anything not in the table is refused. "The related veterinarian"
    // is checked when the appointment is loaded (another's → not found), not here.
    private sealed record Transition(AppointmentStatus From, AppointmentStatus To, Actor Actor, Func<Appointment, string?>? Condition = null);

    private static readonly Transition[] Transitions =
    [
        // Approve: service and veterinarian must still be active (D80b, §5.1/2). No time condition (D81).
        new(AppointmentStatus.Pending, AppointmentStatus.Approved, Actor.Veterinarian, BothActive),
        new(AppointmentStatus.Pending, AppointmentStatus.Approved, Actor.Admin, BothActive),
        // Reject: the reason is required (checked in TransitionAsync, D23).
        new(AppointmentStatus.Pending, AppointmentStatus.Rejected, Actor.Veterinarian),
        new(AppointmentStatus.Pending, AppointmentStatus.Rejected, Actor.Admin),
        new(AppointmentStatus.Pending, AppointmentStatus.Cancelled, Actor.Owner),
        new(AppointmentStatus.Pending, AppointmentStatus.Cancelled, Actor.Admin),
        // D74: a member cancels an approved appointment only before it starts.
        new(AppointmentStatus.Approved, AppointmentStatus.Cancelled, Actor.Owner,
            a => a.StartTime > ClinicClock.Now ? null : "Başlamış veya geçmiş bir randevu iptal edilemez."),
        new(AppointmentStatus.Approved, AppointmentStatus.Cancelled, Actor.Veterinarian),
        new(AppointmentStatus.Approved, AppointmentStatus.Cancelled, Actor.Admin),
        // D74: completed only once the appointment time has come.
        new(AppointmentStatus.Approved, AppointmentStatus.Completed, Actor.Veterinarian, HasStarted),
        new(AppointmentStatus.Approved, AppointmentStatus.Completed, Actor.Admin, HasStarted)
    ];

    // Needs Service and Veterinarian loaded (Include).
    private static string? BothActive(Appointment a) =>
        !a.Service.IsActive ? "Hizmet pasif olduğu için randevu onaylanamaz."
        : !a.Veterinarian.IsActive ? "Hekim pasif olduğu için randevu onaylanamaz."
        : null;

    private static string? HasStarted(Appointment a) =>
        a.StartTime <= ClinicClock.Now ? null : "Randevu saati gelmeden tamamlanamaz.";

    public Task<ServiceResult> CancelByOwnerAsync(string ownerId, int id) =>
        ChangeStatusByOwnerAsync(ownerId, id, AppointmentStatus.Cancelled);

    public async Task<ServiceResult> ChangeStatusByOwnerAsync(string ownerId, int id, AppointmentStatus newStatus)
    {
        // Bad input before the table (D96), as for Admin and Veterinarian.
        if (!Enum.IsDefined(newStatus))
            return ServiceResult.Failure(ServiceErrorType.Validation, "Geçersiz durum.");

        var appointment = await db.Appointments.AsNoTracking()
            .SingleOrDefaultAsync(a => a.Id == id && a.Pet.OwnerId == ownerId);
        if (appointment is null)
            return ServiceResult.Failure(ServiceErrorType.NotFound, AppointmentNotFound);

        // The member has only cancel rows in the table: any other target is refused there (Conflict).
        return await TransitionAsync(appointment, newStatus, Actor.Owner, rejectionReason: null);
    }

    private static string? CheckTransition(Appointment appointment, AppointmentStatus to, Actor actor)
    {
        var transition = Transitions.FirstOrDefault(t => t.From == appointment.Status && t.To == to && t.Actor == actor);
        if (transition is null)
            return $"Bu randevu {appointment.Status.GetDisplayName()} durumunda olduğu için {ActionText(to)}.";
        return transition.Condition?.Invoke(appointment);
    }

    private static string ActionText(AppointmentStatus to) => to switch
    {
        AppointmentStatus.Approved => "onaylanamaz",
        AppointmentStatus.Rejected => "reddedilemez",
        AppointmentStatus.Completed => "tamamlanamaz",
        AppointmentStatus.Cancelled => "iptal edilemez",
        _ => "bu işlem yapılamaz"
    };

    // Order: allowed in the table? → condition → rejection reason. The UPDATE only succeeds if the
    // status is still the one we checked: if someone changed it meanwhile (e.g. two admins approve and
    // reject at the same time), 0 rows → Conflict.
    private async Task<ServiceResult> TransitionAsync(Appointment appointment, AppointmentStatus to, Actor actor, string? rejectionReason)
    {
        var error = CheckTransition(appointment, to, actor);
        if (error is not null)
            return ServiceResult.Failure(ServiceErrorType.Conflict, error);

        if (to == AppointmentStatus.Rejected)
        {
            rejectionReason = rejectionReason?.Trim();   // D60
            if (string.IsNullOrEmpty(rejectionReason))
                return ServiceResult.Failure(ServiceErrorType.Validation, "Red nedeni zorunludur.");
            if (rejectionReason.Length > RejectionReasonMaxLength)
                return ServiceResult.Failure(ServiceErrorType.Validation, $"Red nedeni en fazla {RejectionReasonMaxLength} karakter olabilir.");
        }

        // DecidedAt only for approve/reject (D78), UTC (D29).
        var decided = to is AppointmentStatus.Approved or AppointmentStatus.Rejected;
        var now = DateTime.UtcNow;
        var updatedRows = await db.Appointments
            .Where(a => a.Id == appointment.Id && a.Status == appointment.Status)
            .ExecuteUpdateAsync(s =>
            {
                s.SetProperty(a => a.Status, to);
                if (decided)
                    s.SetProperty(a => a.DecidedAt, now);
                if (to == AppointmentStatus.Rejected)
                    s.SetProperty(a => a.RejectionReason, rejectionReason);
            });
        return updatedRows == 0
            ? ServiceResult.Failure(ServiceErrorType.Conflict, StatusChanged)
            : ServiceResult.Success();
    }

    // ---------- Admin (D15, D19, D66 pattern) ----------
    // No ownership filter: these methods are safe only behind [Authorize(Roles = Admin)].
    // Separate methods, so a forgotten parameter can never mean "everyone's appointments" (D66).

    private IQueryable<Appointment> AdminQuery() =>
        WithDetails(db.Appointments.AsNoTracking()).Include(a => a.Pet).ThenInclude(p => p.Owner);

    public Task<List<Appointment>> GetAllForAdminAsync() =>
        AdminQuery().OrderByDescending(a => a.StartTime).ToListAsync();

    public Task<ServiceResult<List<Appointment>>> GetAllForAdminAsync(AppointmentFilter filter) =>
        FilteredListAsync(AdminQuery(), filter);

    public Task<Appointment?> GetByIdForAdminAsync(int id) =>
        WithDetails(db.Appointments.AsNoTracking())
            .Include(a => a.Pet).ThenInclude(p => p.Owner)
            .SingleOrDefaultAsync(a => a.Id == id);

    public bool CanAdminChangeTo(Appointment appointment, AppointmentStatus newStatus) =>
        CheckTransition(appointment, newStatus, Actor.Admin) is null;

    public async Task<ServiceResult> ChangeStatusByAdminAsync(int id, AppointmentStatus newStatus, string? rejectionReason)
    {
        // An undefined value (e.g. 99) is bad input, not a state problem (D51, as D67's Enum.IsDefined).
        if (!Enum.IsDefined(newStatus))
            return ServiceResult.Failure(ServiceErrorType.Validation, "Geçersiz durum.");

        var appointment = await db.Appointments.AsNoTracking()
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)   // D80b conditions read IsActive
            .SingleOrDefaultAsync(a => a.Id == id);
        if (appointment is null)
            return ServiceResult.Failure(ServiceErrorType.NotFound, AppointmentNotFound);

        return await TransitionAsync(appointment, newStatus, Actor.Admin, rejectionReason);
    }

    // D19: any status. The examination note goes with it (ON DELETE CASCADE, D20).
    public async Task<ServiceResult> DeleteByAdminAsync(int id)
    {
        var deletedRows = await db.Appointments.Where(a => a.Id == id).ExecuteDeleteAsync();
        return deletedRows == 0
            ? ServiceResult.Failure(ServiceErrorType.NotFound, AppointmentNotFound)
            : ServiceResult.Success();
    }

    // ---------- Veterinarian (S6, D27, D80a) ----------

    // The one filter for every Veterinarian method: only the signed-in veterinarian's own appointments
    // (another's → not found, D14), and nothing at all for an inactive veterinarian (D80a).
    // userId comes from the authentication cookie; Veterinarian.UserId links the account to the profile.
    private IQueryable<Appointment> OwnForVeterinarian(string userId) =>
        db.Appointments.AsNoTracking().Where(a => a.Veterinarian.UserId == userId && a.Veterinarian.IsActive);

    private IQueryable<Appointment> VeterinarianListQuery(string userId) =>
        WithDetails(OwnForVeterinarian(userId))
            .Include(a => a.Pet).ThenInclude(p => p.Owner);   // owner's name only on screen (D84)

    public Task<List<Appointment>> GetAllForVeterinarianAsync(string userId) =>
        VeterinarianListQuery(userId).OrderByDescending(a => a.StartTime).ToListAsync();

    public Task<ServiceResult<List<Appointment>>> GetAllForVeterinarianAsync(string userId, AppointmentFilter filter) =>
        FilteredListAsync(VeterinarianListQuery(userId), filter);

    public Task<Appointment?> GetByIdForVeterinarianAsync(string userId, int id) =>
        WithDetails(OwnForVeterinarian(userId))
            .Include(a => a.Pet).ThenInclude(p => p.Owner)
            .SingleOrDefaultAsync(a => a.Id == id);

    public Task<List<Appointment>> GetForPetByVeterinarianAsync(string userId, int petId) =>
        WithDetails(OwnForVeterinarian(userId))
            .Include(a => a.Pet).ThenInclude(p => p.Owner)   // FromEntity reads it; the pet page does not show it
            .Where(a => a.PetId == petId)
            .OrderByDescending(a => a.StartTime)
            .ToListAsync();

    public bool CanVeterinarianChangeTo(Appointment appointment, AppointmentStatus newStatus) =>
        CheckTransition(appointment, newStatus, Actor.Veterinarian) is null;

    public async Task<ServiceResult> ChangeStatusByVeterinarianAsync(string userId, int id, AppointmentStatus newStatus, string? rejectionReason)
    {
        if (!Enum.IsDefined(newStatus))
            return ServiceResult.Failure(ServiceErrorType.Validation, "Geçersiz durum.");

        var appointment = await OwnForVeterinarian(userId)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)   // D80b conditions read IsActive
            .SingleOrDefaultAsync(a => a.Id == id);
        if (appointment is null)
            return ServiceResult.Failure(ServiceErrorType.NotFound, AppointmentNotFound);

        return await TransitionAsync(appointment, newStatus, Actor.Veterinarian, rejectionReason);
    }

    // ---------- examination note (F10, D75) ----------
    // Here and not in a separate service: who may write it comes from the appointment's own rules
    // (own + active veterinarian, Admin, Completed only), so those filters are reused, not copied (D4).

    public bool CanWriteExaminationNote(Appointment appointment) =>
        appointment.Status == AppointmentStatus.Completed;   // §5.2: only for a completed appointment

    public async Task<ServiceResult> SaveExaminationNoteByVeterinarianAsync(
        string userId, int appointmentId, string? diagnosis, string? treatment, string? notes)
    {
        // Same filter as the rest of the panel: another veterinarian's or an inactive one's → not found.
        var appointment = await OwnForVeterinarian(userId).SingleOrDefaultAsync(a => a.Id == appointmentId);
        return await SaveExaminationNoteAsync(appointment, diagnosis, treatment, notes);
    }

    public async Task<ServiceResult> SaveExaminationNoteByAdminAsync(
        int appointmentId, string? diagnosis, string? treatment, string? notes)
    {
        var appointment = await db.Appointments.AsNoTracking().SingleOrDefaultAsync(a => a.Id == appointmentId);
        return await SaveExaminationNoteAsync(appointment, diagnosis, treatment, notes);
    }

    // Adds the note if there is none, otherwise edits it (D75: add + edit, no delete).
    private async Task<ServiceResult> SaveExaminationNoteAsync(Appointment? appointment, string? diagnosis, string? treatment, string? notes)
    {
        if (appointment is null)
            return ServiceResult.Failure(ServiceErrorType.NotFound, AppointmentNotFound);

        if (!CanWriteExaminationNote(appointment))
            return ServiceResult.Failure(ServiceErrorType.Conflict, "Muayene notu yalnızca tamamlanmış randevuya girilebilir.");

        diagnosis = TrimToNull(diagnosis);   // D60
        treatment = TrimToNull(treatment);
        notes = TrimToNull(notes);
        if (diagnosis is null)
            return ServiceResult.Failure(ServiceErrorType.Validation, "Tanı zorunludur.");
        var tooLong = new[] { ("Tanı", diagnosis), ("Tedavi", treatment), ("Notlar", notes) }
            .Where(f => f.Item2?.Length > ExaminationNoteMaxLength)
            .Select(f => $"{f.Item1} en fazla {ExaminationNoteMaxLength} karakter olabilir.")
            .ToArray();
        if (tooLong.Length > 0)
            return ServiceResult.Failure(ServiceErrorType.Validation, tooLong);

        var note = await db.ExaminationNotes.SingleOrDefaultAsync(n => n.AppointmentId == appointment.Id);
        if (note is null)
        {
            note = new ExaminationNote { AppointmentId = appointment.Id, CreatedAt = DateTime.UtcNow };
            db.ExaminationNotes.Add(note);
        }
        // Editing: CreatedAt stays as it was (D75).
        note.Diagnosis = diagnosis;
        note.Treatment = treatment;
        note.Notes = notes;

        try
        {
            await db.SaveChangesAsync();
            return ServiceResult.Success();
        }
        // Editing an existing note while the appointment is deleted: the note goes with it (cascade),
        // so the UPDATE affects 0 rows. EF reports that as a concurrency error, not a PostgreSQL error.
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            return ServiceResult.Failure(ServiceErrorType.NotFound, AppointmentNotFound);
        }
        catch (DbUpdateException ex) when (FindPostgresError(ex) is PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.ForeignKeyViolation)
        {
            db.ChangeTracker.Clear();
            // 23505: someone else added the note meanwhile (AppointmentId is unique, 1:1).
            // 23503: the appointment was deleted meanwhile.
            return FindPostgresError(ex) == PostgresErrorCodes.UniqueViolation
                ? ServiceResult.Failure(ServiceErrorType.Conflict, "Bu randevu için az önce başka bir muayene notu kaydedildi, sayfayı yenileyin.")
                : ServiceResult.Failure(ServiceErrorType.NotFound, AppointmentNotFound);
        }
    }

    private static string? TrimToNull(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    // ---------- helpers ----------

    // ---------- revenue report (§5.6, D25, D10, D97) ----------

    // Completed appointments only; revenue = the snapshot Price, not today's service price.
    // GroupBy + Count + Sum are translated to one SQL GROUP BY (D1: PostgreSQL can sum numeric).
    // The totals are the sums of the rows (same numbers, no second query).
    public async Task<ServiceResult<ServiceSummaryReport>> GetServiceSummaryForAdminAsync(DateOnly? from, DateOnly? to)
    {
        var error = CheckDateRange(from, to);
        if (error is not null)
            return ServiceResult<ServiceSummaryReport>.Failure(ServiceErrorType.Validation, error);

        var query = db.Appointments.AsNoTracking().Where(a => a.Status == AppointmentStatus.Completed);
        if (from is { } f)
        {
            var fromStart = f.ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartTime >= fromStart);
        }
        if (to is { } t)
        {
            var afterTo = EndOfDay(t);   // "to" included (whole day)
            query = query.Where(a => a.StartTime < afterTo);
        }

        // Anonymous type first: EF can ORDER BY its members in SQL (not those of a record built by its constructor);
        // the rows become records in memory.
        var rows = (await query
                .GroupBy(a => new { a.ServiceId, a.Service.Name })
                .Select(g => new { g.Key.ServiceId, g.Key.Name, Count = g.Count(), Revenue = g.Sum(a => a.Price) })
                .OrderByDescending(r => r.Revenue).ThenBy(r => r.Name)
                .ToListAsync())
            .Select(r => new ServiceSummaryRow(r.ServiceId, r.Name, r.Count, r.Revenue))
            .ToList();

        return ServiceResult<ServiceSummaryReport>.Success(
            new ServiceSummaryReport(rows, rows.Sum(r => r.AppointmentCount), rows.Sum(r => r.Revenue)));
    }

    // D95: LINQ filters on one of the role queries above; EF turns them into the SQL WHERE.
    // A day filter compares StartTime with midnights, so "to" includes the whole day.
    private static async Task<ServiceResult<List<Appointment>>> FilteredListAsync(IQueryable<Appointment> query, AppointmentFilter filter)
    {
        var error = CheckDateRange(filter.From, filter.To);
        if (error is not null)
            return ServiceResult<List<Appointment>>.Failure(ServiceErrorType.Validation, error);

        // An undefined status (99, "abc") never gets here: query-string binding already answers 400.
        if (filter.Status is { } status)
            query = query.Where(a => a.Status == status);
        if (filter.VeterinarianId is { } veterinarianId)
            query = query.Where(a => a.VeterinarianId == veterinarianId);
        if (filter.From is { } from)
        {
            var fromStart = from.ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartTime >= fromStart);
        }
        if (filter.To is { } to)
        {
            var afterTo = EndOfDay(to);
            query = query.Where(a => a.StartTime < afterTo);
        }

        return ServiceResult<List<Appointment>>.Success(await query.OrderByDescending(a => a.StartTime).ToListAsync());
    }

    // Shared by the filtered lists and the revenue report (D95, D97).
    private static string? CheckDateRange(DateOnly? from, DateOnly? to) =>
        from > to ? "Başlangıç tarihi (from), bitiş tarihinden (to) sonra olamaz." : null;

    // Exclusive end of a day = the next midnight, used as "StartTime < EndOfDay(day)" (D123).
    // 9999-12-31 has no next day (AddDays would throw): DateTime.MaxValue, which Npgsql sends as 'infinity' (no upper limit).
    // Only for comparing in SQL: never add days or minutes to the result.
    private static DateTime EndOfDay(DateOnly day) =>
        day == DateOnly.MaxValue ? DateTime.MaxValue : day.AddDays(1).ToDateTime(TimeOnly.MinValue);

    private static IQueryable<Appointment> WithDetails(IQueryable<Appointment> query) =>
        query.Include(a => a.Pet)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian).ThenInclude(v => v.User)
            .Include(a => a.ExaminationNote);

    // D71: the overlap check (rule 6) and the write run in ONE serializable transaction. If two requests
    // read "free" for the same slot at the same time, PostgreSQL lets only one commit; the other gets 40001.
    // Editing (D19) uses it too: the appointment itself is excluded by its Id, and its status is checked
    // again here (D83) — an approval committed meanwhile makes our UPDATE fail with 40001.
    private async Task<ServiceResult<int>> SaveWithoutConflictAsync(Appointment appointment, string petName)
    {
        // Read once, before saving: after a successful INSERT EF writes the new Id into the entity, and a
        // 40001 thrown later by Commit (rolled back) would otherwise make a new booking look like an edit.
        var isNew = appointment.Id == 0;
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            if (!isNew && !await db.Appointments.AnyAsync(a => a.Id == appointment.Id && a.Status == AppointmentStatus.Pending))
                return ServiceResult<int>.Failure(ServiceErrorType.Conflict, StatusChanged);

            var conflict = await FindConflictAsync(appointment, petName);
            if (conflict is not null)
                return ServiceResult<int>.Failure(ServiceErrorType.Conflict, conflict);   // dispose = rollback

            if (isNew)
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
            // Editing: the status may have changed meanwhile (e.g. approved) — same method, ask the database.
            if (!isNew && !await db.Appointments.AnyAsync(a => a.Id == appointment.Id && a.Status == AppointmentStatus.Pending))
                return ServiceResult<int>.Failure(ServiceErrorType.Conflict, StatusChanged);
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
        var (service, error) = await CheckServiceAsync(serviceId);
        if (error is not null)
            return (null, error);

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

    // Rule 2, service part: also used alone by GetAvailableVeterinariansAsync (D93).
    private async Task<(Service? Service, string? Error)> CheckServiceAsync(int serviceId)
    {
        var service = await db.Services.AsNoTracking().SingleOrDefaultAsync(s => s.Id == serviceId);
        return service is null || !service.IsActive
            ? (null, "Seçilen hizmet şu anda randevuya açık değil.")
            : (service, null);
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
