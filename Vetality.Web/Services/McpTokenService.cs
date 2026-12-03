using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Vetality.Web.Data;
using Vetality.Web.Models.Entities;

namespace Vetality.Web.Services;

public class McpTokenService(AppDbContext db) : IMcpTokenService
{
    public async Task<ApplicationUser?> FindUserByTokenAsync(string rawToken)
    {
        var hash = ComputeHash(rawToken);
        var now = DateTime.UtcNow;   // compared with timestamptz columns → UTC (D42)

        return await db.McpAccessTokens
            .Where(t => t.TokenHash == hash                          // uses the unique index
                        && t.RevokedAt == null                       // not revoked
                        && (t.ExpiresAt == null || t.ExpiresAt > now)) // not expired
            .Select(t => t.User)
            .SingleOrDefaultAsync();
    }

    // SHA-256 → lowercase hex (64 chars). Same format as `shasum -a 256` used to create test tokens.
    // A fast, unsalted hash is enough: the token is 256 random bits (cannot be guessed), and
    // no salt means the same token always gives the same hash, so it can be found via the index.
    private static string ComputeHash(string rawToken) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));
}
