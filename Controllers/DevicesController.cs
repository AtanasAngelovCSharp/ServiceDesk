using Microsoft.AspNetCore.Mvc;
using ServiceDesk.Services.Interfaces;

namespace ServiceDesk.Controllers;

public class DevicesController : Controller
{
    private readonly IDeviceService deviceService;

    public DevicesController(IDeviceService deviceService)
    {
        this.deviceService = deviceService;
    }

    public async Task<IActionResult> Index()
    {
        var devices = await deviceService.GetAllAsync();
        return View(devices);
    }

    public async Task<IActionResult> Details(int id)
    {
        var device = await deviceService.GetByIdAsync(id);
        if (device == null)
        {
            return NotFound();
        }

        return View(device);
    }
}