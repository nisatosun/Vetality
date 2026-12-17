using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Vetality.Web.Data;
using Vetality.Web.Models.Entities;

namespace Vetality.Web.Services;

public class McpTokenService(AppDbContext db) : IMcpTokenService
{
    private const int NameMaxLength = 100;   // column length (D60)
    private const int TokenBytes = 32;       // 256 random bits (D53)
    private static readonly int[] AllowedExpiryDays = [30, 90, 365];   // or null = no time limit (D120)

    public async Task<ApplicationUser?> FindUserByTokenAsync(string rawToken)
    {
        var hash = ComputeHash(rawToken);
        var now = DateTime.UtcNow;   // compared with timestamptz columns → UTC (D42)

        var token = await db.McpAccessTokens.AsNoTracking()
            .Where(t => t.TokenHash == hash                          // uses the unique index
                        && t.RevokedAt == null                       // not revoked
                        && (t.ExpiresAt == null || t.ExpiresAt > now)) // not expired
            .Include(t => t.User)
            .SingleOrDefaultAsync();
        if (token is null)
            return null;

        // "Son kullanım" on the member's token page (D120).
        await db.McpAccessTokens.Where(t => t.Id == token.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.LastUsedAt, now));
        return token.User;
    }

    public async Task<ServiceResult<string>> CreateAsync(string userId, string name, int? expiryDays)
    {
        name = name?.Trim() ?? string.Empty;   // D60
        if (name.Length == 0)
            return ServiceResult<string>.Failure(ServiceErrorType.Validation, "Token adı zorunludur.");
        if (name.Length > NameMaxLength)
            return ServiceResult<string>.Failure(ServiceErrorType.Validation, $"Token adı en fazla {NameMaxLength} karakter olabilir.");

        if (expiryDays is { } days && !AllowedExpiryDays.Contains(days))
            return ServiceResult<string>.Failure(ServiceErrorType.Validation, "Geçerlilik süresi geçersiz.");

        // RandomNumberGenerator = cryptographic randomness (System.Random can be predicted).
        var rawToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(TokenBytes));

        // expiryDays null → ExpiresAt null: no time limit, the member revokes it instead (D104, D120).
        var now = DateTime.UtcNow;
        db.McpAccessTokens.Add(new McpAccessToken
        {
            UserId = userId,
            Name = name,
            TokenHash = ComputeHash(rawToken),
            CreatedAt = now,
            ExpiresAt = expiryDays is { } validDays ? now.AddDays(validDays) : null
        });
        await db.SaveChangesAsync();
        return ServiceResult<string>.Success(rawToken);
    }

    public Task<List<McpAccessToken>> ListForUserAsync(string userId) =>
        db.McpAccessTokens.AsNoTracking()
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();

    // Id AND owner in the same UPDATE: another member's token is simply "not found" (S8, D14).
    // The row stays (soft revoke), so the member still sees it in the list.
    public async Task<ServiceResult> RevokeAsync(string userId, int id)
    {
        var now = DateTime.UtcNow;
        var revokedRows = await db.McpAccessTokens
            .Where(t => t.Id == id && t.UserId == userId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now));
        return revokedRows == 0
            ? ServiceResult.Failure(ServiceErrorType.NotFound, "Token bulunamadı.")
            : ServiceResult.Success();
    }

    // SHA-256 → lowercase hex (64 chars). Same format as `shasum -a 256` used to create test tokens.
    // A fast, unsalted hash is enough: the token is 256 random bits (cannot be guessed), and
    // no salt means the same token always gives the same hash, so it can be found via the index.
    private static string ComputeHash(string rawToken) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));
}
