using Mawaeed.Web.Infrastructure;
using Mawaeed.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mawaeed.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = AdminPolicy.Name)]
public class DashboardController : Controller
{
    private readonly AdminService _admin;

    public DashboardController(AdminService admin)
    {
        _admin = admin;
    }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var model = await _admin.GetDashboardAsync(ct);
        return View(model);
    }
}
