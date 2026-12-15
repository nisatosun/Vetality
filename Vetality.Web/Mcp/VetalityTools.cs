using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Vetality.Web.DTOs;
using Vetality.Web.Services;

namespace Vetality.Web.Mcp;

// The tools an AI assistant can call (F18). No rule here: each tool calls the same services as MVC and the API (F19).
// Tool and parameter names are Turkish because the client sees them (PDF, D17); C# method names are English.
// The [Description] texts are what the assistant reads to decide when and how to call a tool.
[McpServerToolType]
public class VetalityTools(
    IAppointmentService appointmentService,
    IPetService petService,
    IVaccinationService vaccinationService,
    IHttpContextAccessor httpContextAccessor)
{
    // The token's owner (McpTokenAuthenticationHandler); never a tool parameter (F20, S8).
    private string UserId => httpContextAccessor.HttpContext!.User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [McpServerTool(Name = "hizmetleri_listele")]
    [Description("Klinikte randevu alınabilen hizmetleri listeler: Id, ad, açıklama, süre (dakika) ve ücret (TL). "
        + "Diğer araçların istediği hizmetId buradan öğrenilir.")]
    public async Task<CallToolResult> ListServicesAsync()
    {
        var services = await appointmentService.GetBookableServicesAsync();
        return McpToolResults.Success(services.Select(ServiceDto.FromEntity).ToList());
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Seçilen hizmet için verilen günde boş saati olan veteriner hekimleri ve randevu başlangıç saatlerini listeler. "
        + "Saatler klinik saatidir. Boş liste, o gün uygun saat olmadığını gösterir.")]
    public async Task<CallToolResult> GetAvailableSlotsAsync(
        [Description("Hizmetin Id'si (hizmetleri_listele aracından).")] int hizmetId,
        [Description("Gün, yyyy-MM-dd biçiminde. Örnek: 2026-12-21")] string tarih)
    {
        // Text and not DateOnly: for a bad value the SDK would answer with a general English error (D100).
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            return McpToolResults.Error(ServiceResult.Failure(ServiceErrorType.Validation,
                "Tarih geçerli değil. Beklenen biçim: yyyy-MM-dd (örnek: 2026-12-21)."));

        var result = await appointmentService.GetAvailableVeterinariansAsync(hizmetId, date);
        return result.Succeeded
            ? McpToolResults.Success(result.Value!.Select(AvailableVeterinarianDto.FromResult).ToList())
            : McpToolResults.Error(result);
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Kullanıcının kendi hayvanının aşı geçmişini (history) ve yaklaşan aşı dozlarını (upcoming) getirir. "
        + "Tarihler yyyy-MM-dd biçimindedir; nextDoseDate bir sonraki doz tarihidir.")]
    public async Task<CallToolResult> GetVaccinationScheduleAsync(
        [Description("Hayvanın tam adı, büyük/küçük harf fark etmez. Örnek: Pamuk")] string hayvanAdi)
    {
        var found = await petService.FindOwnedByNameAsync(UserId, hayvanAdi);   // D26
        if (!found.Succeeded)
            return McpToolResults.Error(found);

        // The ownership-checked details method loads the vaccinations, as in the API (D94).
        var pet = await petService.GetOwnedByIdAsync(UserId, found.Value!.Id);
        if (pet is null)   // deleted meanwhile
            return McpToolResults.Error(ServiceResult.Failure(ServiceErrorType.NotFound, "Hayvan bulunamadı."));

        return McpToolResults.Success(VaccinationScheduleDto.FromSchedule(pet, vaccinationService.BuildSchedule(pet.Vaccinations)));
    }
}
