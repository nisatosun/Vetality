using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetality.Web.Authorization;
using Vetality.Web.Services;
using Vetality.Web.ViewModels.Admin;

namespace Vetality.Web.Areas.Admin.Controllers;

// User list with roles (S6, D122): read-only. A role is given only when the account is created
// (member: registration, veterinarian: Admin's form), because it belongs together with the profile (D21).
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class UsersController(IAccountService accountService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var users = await accountService.GetUsersAsync();
        return View(users.Select(UserRowViewModel.FromSummary).ToList());
    }
}
