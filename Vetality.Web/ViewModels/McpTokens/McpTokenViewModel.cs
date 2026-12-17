using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Vetality.Web.Models.Entities;
using Vetality.Web.Services;

namespace Vetality.Web.ViewModels.McpTokens;

// The MCP token page (F20, D103, D104): create form + the member's tokens.
public class McpTokenViewModel
{
    // The only value read from the form. Limit = column length (D60); the service checks it again.
    [Display(Name = "Token etiketi")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Name { get; set; } = string.Empty;

    // 30, 90, 365 or empty = until revoked; checked by the service (D120).
    [Display(Name = "Geçerlilik süresi")]
    public int? ExpiryDays { get; set; } = 90;

    // Raw token: filled only in the answer to a successful create, shown once (D104).
    [BindNever]
    public string? NewToken { get; set; }

    [BindNever]
    public List<McpTokenRow> Tokens { get; set; } = [];
}

// One table row. No TokenHash: it must never reach the page (D104).
public record McpTokenRow(int Id, string Name, DateTime CreatedAt, DateTime? LastUsedAt, DateTime? ExpiresAt, DateTime? RevokedAt)
{
    public bool IsExpired => ExpiresAt <= ClinicClock.Now;   // same time scale: both clinic time

    // UTC audit times → clinic time for the screen (D29).
    public static McpTokenRow FromEntity(McpAccessToken t) => new(
        t.Id, t.Name, ClinicClock.ToClinicTime(t.CreatedAt), ToClinicTime(t.LastUsedAt), ToClinicTime(t.ExpiresAt), ToClinicTime(t.RevokedAt));

    private static DateTime? ToClinicTime(DateTime? utc) => utc is { } value ? ClinicClock.ToClinicTime(value) : null;
}
