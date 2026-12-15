using Vetality.Web.Models.Entities;

namespace Vetality.Web.Services;

// MCP personal access token rules (D8, D104, F20).
// userId always comes from the signed-in user (controller), never from a form (S8).
public interface IMcpTokenService
{
    // Returns the token's owner if the token exists, is not revoked and not expired; otherwise null.
    Task<ApplicationUser?> FindUserByTokenAsync(string rawToken);

    // Returns the raw token: the only moment it exists outside the member's client.
    // The database keeps just its hash. Empty or too long name → Validation.
    Task<ServiceResult<string>> CreateAsync(string userId, string name);

    // The member's own tokens, newest first, revoked ones included.
    Task<List<McpAccessToken>> ListForUserAsync(string userId);

    // Another member's, a missing or an already revoked token → NotFound (D14).
    Task<ServiceResult> RevokeAsync(string userId, int id);
}
