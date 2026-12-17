using Vetality.Web.Models.Entities;
using Vetality.Web.Models.Enums;

namespace Vetality.Web.Services;

// Appointment rules (ARCHITECTURE §5.1–5.3). MVC now, REST API (07) and MCP (08) later call the same methods (F19).
public interface IAppointmentService
{
    // Active services, for the booking form.
    Task<List<Service>> GetBookableServicesAsync();

    // Active veterinarians who offer the (active) service, with their user (name).
    Task<List<Veterinarian>> GetVeterinariansForServiceAsync(int serviceId);

    // Free start times on that day, 15-minute grid (§5.3, D16). Past date → empty list.
    Task<ServiceResult<List<DateTime>>> GetAvailableSlotsAsync(int veterinarianId, int serviceId, DateOnly date);

    // Every active veterinarian offering the service, each with GetAvailableSlotsAsync's result (no rule repeated, F19);
    // only those with at least one free time (D93). Missing/inactive service → Validation, the same message as booking.
    // Used by GET /api/availability (07) and the MCP tool uygun_saatler (08).
    Task<ServiceResult<List<VeterinarianSlots>>> GetAvailableVeterinariansAsync(int serviceId, DateOnly date);

    // While editing: the appointment's own time counts as free. Only the member's own Pending appointment, else NotFound.
    Task<ServiceResult<List<DateTime>>> GetAvailableSlotsForEditAsync(
        string ownerId, int appointmentId, int veterinarianId, int serviceId, DateOnly date);

    // Booking form (D118): free AND taken times of the day. With appointmentId (edit) the rules of GetAvailableSlotsForEditAsync.
    Task<ServiceResult<List<DaySlot>>> GetDaySlotsAsync(
        string ownerId, int? appointmentId, int veterinarianId, int serviceId, DateOnly date);

    // Appointments of the member's own pets (with pet, service, veterinarian and examination note).
    Task<List<Appointment>> GetOwnedAsync(string ownerId);

    // Another member's appointment → null (D14).
    Task<Appointment?> GetOwnedByIdAsync(string ownerId, int id);

    // Completed appointments of the member's own pet that have an examination note, newest first (D119).
    Task<List<Appointment>> GetExaminationHistoryAsync(string ownerId, int petId);

    // For the buttons on the details page; the same rules the service applies.
    bool CanOwnerEdit(Appointment appointment);
    bool CanOwnerCancel(Appointment appointment);

    // Only the fields a member may choose; no entity → no overposting. Returns the new appointment's Id.
    // startTime: clinic local time, Kind=Unspecified (D29, D42).
    Task<ServiceResult<int>> CreateAsync(
        string ownerId, int petId, int serviceId, int veterinarianId, DateTime startTime, string? ownerNote);

    // Own Pending appointment only (D19); all §5.1 rules again, snapshot refreshed, pet unchanged (D83).
    Task<ServiceResult> UpdateAsync(
        string ownerId, int id, int serviceId, int veterinarianId, DateTime startTime, string? ownerNote);

    // Pending → Cancelled; Approved → Cancelled only before it starts (D23, D74). Calls ChangeStatusByOwnerAsync.
    Task<ServiceResult> CancelByOwnerAsync(string ownerId, int id);

    // D96 (PATCH .../status for a member): undefined value → Validation; then the same transition table (Actor.Owner),
    // so anything but an allowed cancel → Conflict. Another member's appointment → NotFound (D14).
    Task<ServiceResult> ChangeStatusByOwnerAsync(string ownerId, int id, AppointmentStatus newStatus);

    // ---------- filtered lists (F16, S9, D95): same queries as the plain lists, plus LINQ filters ----------
    // ServiceResult because a filter can be invalid (from > to, undefined status → Validation).
    // Overloads, so the MVC callers of the plain lists do not change.
    Task<ServiceResult<List<Appointment>>> GetOwnedAsync(string ownerId, AppointmentFilter filter);
    Task<ServiceResult<List<Appointment>>> GetAllForAdminAsync(AppointmentFilter filter);
    Task<ServiceResult<List<Appointment>>> GetAllForVeterinarianAsync(string userId, AppointmentFilter filter);

    // ---------- Admin (D66 pattern: separate methods, no ownership filter; only behind the Admin role) ----------

    Task<List<Appointment>> GetAllForAdminAsync();
    Task<Appointment?> GetByIdForAdminAsync(int id);

    // One method for every status change (§5.2); 07's PATCH .../status can call it too (F19).
    // Undefined status → Validation; not allowed now → Conflict; reason required for Rejected.
    Task<ServiceResult> ChangeStatusByAdminAsync(int id, AppointmentStatus newStatus, string? rejectionReason);

    // Revenue report by service (§5.6, D25, D97): Completed only, snapshot Price (D10); from/to optional days of
    // StartTime, "to" included; from > to → Validation. Behind the Admin role only (no ownership filter).
    Task<ServiceResult<ServiceSummaryReport>> GetServiceSummaryForAdminAsync(DateOnly? from, DateOnly? to);

    // Permanent delete, any status (D19); the examination note is deleted with it.
    Task<ServiceResult> DeleteByAdminAsync(int id);

    // For the buttons; reads the same transition table.
    bool CanAdminChangeTo(Appointment appointment, AppointmentStatus newStatus);

    // ---------- Veterinarian: own appointments only; inactive veterinarian → empty / NotFound (D80a) ----------

    Task<List<Appointment>> GetAllForVeterinarianAsync(string userId);
    Task<Appointment?> GetByIdForVeterinarianAsync(string userId, int id);

    // The pet page (D77): this pet's appointments with THIS veterinarian only (any status), with their notes.
    // Other veterinarians' appointments and notes are never included. Empty for an inactive veterinarian (D80a).
    Task<List<Appointment>> GetForPetByVeterinarianAsync(string userId, int petId);
    Task<ServiceResult> ChangeStatusByVeterinarianAsync(string userId, int id, AppointmentStatus newStatus, string? rejectionReason);
    bool CanVeterinarianChangeTo(Appointment appointment, AppointmentStatus newStatus);

    // ---------- examination note (F10, D75): add if none, else edit; Completed only ----------

    // Veterinarian: own + active filter (another's → NotFound). Admin: any appointment.
    Task<ServiceResult> SaveExaminationNoteByVeterinarianAsync(string userId, int appointmentId, string? diagnosis, string? treatment, string? notes);
    Task<ServiceResult> SaveExaminationNoteByAdminAsync(int appointmentId, string? diagnosis, string? treatment, string? notes);
    bool CanWriteExaminationNote(Appointment appointment);
}

// Optional list filters (D95). Dates are days of StartTime; To is included.
// VeterinarianId: the Admin list's veterinarian filter (D119).
public record AppointmentFilter(AppointmentStatus? Status, DateOnly? From, DateOnly? To, int? VeterinarianId = null);

// One row of the revenue report and the whole report (D97).
public record ServiceSummaryRow(int ServiceId, string ServiceName, int AppointmentCount, decimal Revenue);
public record ServiceSummaryReport(List<ServiceSummaryRow> Rows, int TotalCount, decimal TotalRevenue);

// A start time inside the working hours; IsFree = false → taken or already past (D118).
public record DaySlot(DateTime Start, bool IsFree);

// A veterinarian and their free start times on one day (D93).
public record VeterinarianSlots(Veterinarian Veterinarian, List<DateTime> Slots);
