namespace Vetality.Web.Models.Entities;

// Personal access token for the MCP endpoint (D8, F20). The member gives the raw token to the
// AI client; the database stores only its SHA-256 hash, so a leaked table reveals no usable token.
public class McpAccessToken
{
    public int Id { get; set; }

    // FK → AspNetUsers.Id (the member the token acts as). Cascade (D52).
    public string UserId { get; set; } = string.Empty;

    public ApplicationUser User { get; set; } = null!;

    // SHA-256 of the raw token, lowercase hex (64 chars). Unique: looked up on every MCP request.
    public string TokenHash { get; set; } = string.Empty;

    // Label chosen by the member, e.g. "VS Code".
    public string Name { get; set; } = string.Empty;

    // Audit fields: UTC → timestamptz (D29, D42).
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // null = never expires.
    public DateTime? ExpiresAt { get; set; }

    // Last successful MCP request with this token; null = never used (D120).
    public DateTime? LastUsedAt { get; set; }

    // null = active; set when the member revokes the token.
    public DateTime? RevokedAt { get; set; }
}
