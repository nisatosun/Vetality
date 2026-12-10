using Vetality.Web.Models.Entities;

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

    // Only the fields a member may choose; no entity → no overposting. Returns the new appointment's Id.
    // startTime: clinic local time, Kind=Unspecified (D29, D42).
    Task<ServiceResult<int>> CreateAsync(
        string ownerId, int petId, int serviceId, int veterinarianId, DateTime startTime, string? ownerNote);
}
