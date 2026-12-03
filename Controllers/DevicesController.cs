using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServiceDesk.Services.Interfaces;
using ServiceDesk.ViewModels.Devices;

namespace ServiceDesk.Controllers;

[Authorize]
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

    public async Task<IActionResult> Create(int? customerId)
    {
        var model = new DeviceFormViewModel
        {
            CustomerId = customerId ?? 0,
            Customers = await deviceService.GetCustomersAsync()
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DeviceFormViewModel formModel)
    {
        // Protects against a tampered form that sends an id of a customer that does not exist
        if (formModel.CustomerId > 0 && !await deviceService.CustomerExistsAsync(formModel.CustomerId))
        {
            ModelState.AddModelError(nameof(formModel.CustomerId), "Избраният клиент не съществува.");
        }

        if (!ModelState.IsValid)
        {
            formModel.Customers = await deviceService.GetCustomersAsync();
            return View(formModel);
        }

        await deviceService.CreateAsync(formModel);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var model = await deviceService.GetForEditAsync(id);
        if (model == null)
        {
            return NotFound();
        }

        model.Customers = await deviceService.GetCustomersAsync();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, DeviceFormViewModel formModel)
    {
        if (formModel.CustomerId > 0 && !await deviceService.CustomerExistsAsync(formModel.CustomerId))
        {
            ModelState.AddModelError(nameof(formModel.CustomerId), "Избраният клиент не съществува.");
        }

        if (!ModelState.IsValid)
        {
            formModel.Customers = await deviceService.GetCustomersAsync();
            return View(formModel);
        }

        bool success = await deviceService.EditAsync(id, formModel);
        if (!success)
        {
            return NotFound();
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var device = await deviceService.GetByIdAsync(id);
        if (device == null)
        {
            return NotFound();
        }

        return View(device);
    }

    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        // A device with service requests cannot be deleted, the page explains why
        if (await deviceService.HasRequestsAsync(id))
        {
            return RedirectToAction(nameof(Delete), new { id });
        }

        bool success = await deviceService.DeleteAsync(id);
        if (!success)
        {
            return NotFound();
        }

        return RedirectToAction(nameof(Index));
    }
}