using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetality.Web.Authorization;

namespace Vetality.Web.Areas.Admin.Controllers;

// Admin panel entry point (S4). Skeleton only; admin screens come in Session 04.
// [Area]      → this controller belongs to the "Admin" area (URL: /Admin/...).
// [Authorize] → on the class, so every action here (now and later) requires the Admin role (S6):
//               anonymous → login page, signed in without the role → AccessDenied.
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class DashboardController : Controller
{
    public IActionResult Index() => View();
}
