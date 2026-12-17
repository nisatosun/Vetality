using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Vetality.Web.Authorization;
using Vetality.Web.Models.Entities;
using Vetality.Web.Services;
using Vetality.Web.ViewModels.McpTokens;

namespace Vetality.Web.Controllers;

// A member's own MCP access tokens (F20, D103). Members only, like /mcp itself (ARCHITECTURE §3).
// Rules and ownership are in McpTokenService (D4).
[Authorize(Roles = Roles.Uye)]
public class McpTokensController(IMcpTokenService tokenService, UserManager<ApplicationUser> userManager) : Controller
{
    // From the authentication cookie, never from the form or the URL (S8).
    private string UserId => userManager.GetUserId(User)!;

    [HttpGet]
    public Task<IActionResult> Index() => PageAsync(new McpTokenViewModel());

    // The raw token is written straight into this answer and nowhere else: no redirect, TempData,
    // cookie or log (D104). NoStore: the browser must not keep a copy of the page.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Create(McpTokenViewModel model)
    {
        if (!ModelState.IsValid)
            return await PageAsync(model);

        var result = await tokenService.CreateAsync(UserId, model.Name, model.ExpiryDays);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error);
            return await PageAsync(model);
        }

        ModelState.Clear();   // otherwise the name just used would stay in the form
        return await PageAsync(new McpTokenViewModel { NewToken = result.Value });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revoke([FromRoute] int id)
    {
        var result = await tokenService.RevokeAsync(UserId, id);
        return result.Succeeded ? RedirectToAction("Index") : NotFound();   // another member's token → 404 (D14)
    }

    private async Task<IActionResult> PageAsync(McpTokenViewModel model)
    {
        model.Tokens = (await tokenService.ListForUserAsync(UserId)).Select(McpTokenRow.FromEntity).ToList();
        return View("Index", model);
    }
}
