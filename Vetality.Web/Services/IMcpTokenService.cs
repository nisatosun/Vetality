using Vetality.Web.Models.Entities;

namespace Vetality.Web.Services;

// MCP personal access token rules (D8, F20). Session 03: lookup only.
// Session 08 adds create (shown once) and revoke for the member's profile page.
public interface IMcpTokenService
{
    // Returns the token's owner if the token exists, is not revoked and not expired; otherwise null.
    Task<ApplicationUser?> FindUserByTokenAsync(string rawToken);
}
