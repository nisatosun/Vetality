using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Vetality.Web.Models.Entities;
using Vetality.Web.Services;

namespace Vetality.Web.Mcp;

// Second authentication scheme next to Identity's cookie (F20, D8). Used only on /mcp:
// reads "Authorization: Bearer <token>" and turns a valid token into the token owner's identity.
// Not the default scheme, so MVC pages keep using the cookie. When it challenges, the response
// is 401 (not a 302 redirect to the login page, which an MCP client could not follow).
public class McpTokenAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IMcpTokenService tokenService,
    IUserClaimsPrincipalFactory<ApplicationUser> principalFactory)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "McpToken";

    private const string BearerPrefix = "Bearer ";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string? header = Request.Headers.Authorization;
        if (string.IsNullOrEmpty(header) || !header.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();   // no token sent → anonymous → 401 on /mcp

        var rawToken = header[BearerPrefix.Length..].Trim();

        // Validity rules (revoked / expired) live in the service (CLAUDE.md: rules only in Services).
        var user = await tokenService.FindUserByTokenAsync(rawToken);
        if (user is null)
            return AuthenticateResult.Fail("Geçersiz, iptal edilmiş veya süresi dolmuş MCP token'ı.");   // never log the token

        // Same claims as the login cookie (user id, e-mail, roles), built by Identity.
        var principal = await principalFactory.CreateAsync(user);
        return AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName));
    }
}
