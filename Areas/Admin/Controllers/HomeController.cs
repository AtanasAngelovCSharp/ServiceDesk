using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServiceDesk.Common;
using ServiceDesk.Services.Interfaces;

namespace ServiceDesk.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = RoleConstants.AdministratorRoleName)]
public class HomeController : Controller
{
    private readonly IAdminService adminService;

    public HomeController(IAdminService adminService)
    {
        this.adminService = adminService;
    }

    public async Task<IActionResult> Index()
    {
        var model = await adminService.GetDashboardAsync();
        return View(model);
    }
}