using System.ComponentModel;
using System.Security.Claims;
using ModelContextProtocol.Server;

namespace Vetality.Web.Mcp;

// TRIAL TOOL (D33) — proves "token → correct user" before Session 08.
// Not one of the F18 tools: DELETE in Session 08 (noted in PROJECT_STATUS).
// Tool name in Turkish, C# method in English (D17).
// Not a static class: WithTools<T>() needs it as a type argument (static classes cannot be one).
[McpServerToolType]
public class WhoAmITool
{
    // The SDK (2.4.0) does not pass ClaimsPrincipal to tools directly; it flows the HTTP context
    // of the request, so the signed-in user is read via IHttpContextAccessor (resolved from DI,
    // not part of the tool's input schema).
    [McpServerTool(Name = "kimim")]
    [Description("Bu MCP bağlantısının hangi Vetality kullanıcısı adına çalıştığını gösterir (deneme aracı).")]
    public static string WhoAmI(IHttpContextAccessor httpContextAccessor)
    {
        var user = httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
            return "Kimliği doğrulanmış kullanıcı yok.";

        var roles = user.FindAll(ClaimTypes.Role).Select(c => c.Value);
        return $"Kullanıcı: {user.Identity.Name} · Roller: {string.Join(", ", roles)}";
    }
}
