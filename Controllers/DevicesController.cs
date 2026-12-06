using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServiceDesk.Common;
using ServiceDesk.Services.Interfaces;
using ServiceDesk.ViewModels.Devices;
using static ServiceDesk.Common.RoleConstants;

namespace ServiceDesk.Controllers;

[Authorize]
public class DevicesController : Controller
{
    private readonly IDeviceService deviceService;
    private readonly ICustomerService customerService;

    public DevicesController(IDeviceService deviceService, ICustomerService customerService)
    {
        this.deviceService = deviceService;
        this.customerService = customerService;
    }

    private bool IsAdministrator => User.IsInRole(AdministratorRoleName);

    public async Task<IActionResult> Index()
    {
        if (IsAdministrator)
        {
            return View(await deviceService.GetAllAsync());
        }

        int? ownCustomerId = await GetCurrentCustomerIdAsync();
        if (ownCustomerId == null)
        {
            return View("NoCustomerProfile");
        }

        return View(await deviceService.GetAllAsync(ownCustomerId));
    }

    public async Task<IActionResult> Details(int id)
    {
        if (!await CanAccessAsync(id))
        {
            return NotFound();
        }

        var device = await deviceService.GetByIdAsync(id);
        if (device == null)
        {
            return NotFound();
        }

        return View(device);
    }

    public async Task<IActionResult> Create(int? customerId)
    {
        var model = new DeviceFormViewModel();

        if (IsAdministrator)
        {
            model.CustomerId = customerId ?? 0;
            model.Customers = await deviceService.GetCustomersAsync();
        }
        else if (await GetCurrentCustomerIdAsync() == null)
        {
            return View("NoCustomerProfile");
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DeviceFormViewModel formModel)
    {
        if (!await SetOwnerAsync(formModel))
        {
            return View("NoCustomerProfile");
        }

        if (!ModelState.IsValid)
        {
            await FillCustomersAsync(formModel);
            return View(formModel);
        }

        await deviceService.CreateAsync(formModel);
        TempData[TempDataKeys.SuccessMessage] = "Устройството е добавено.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        if (!await CanAccessAsync(id))
        {
            return NotFound();
        }

        var model = await deviceService.GetForEditAsync(id);
        if (model == null)
        {
            return NotFound();
        }

        await FillCustomersAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, DeviceFormViewModel formModel)
    {
        if (!await CanAccessAsync(id))
        {
            return NotFound();
        }

        await SetOwnerAsync(formModel);

        if (!ModelState.IsValid)
        {
            await FillCustomersAsync(formModel);
            return View(formModel);
        }

        bool success = await deviceService.EditAsync(id, formModel);
        if (!success)
        {
            return NotFound();
        }

        TempData[TempDataKeys.SuccessMessage] = "Промените са запазени.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        if (!await CanAccessAsync(id))
        {
            return NotFound();
        }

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
        if (!await CanAccessAsync(id))
        {
            return NotFound();
        }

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

        TempData[TempDataKeys.SuccessMessage] = "Устройството е изтрито.";
        return RedirectToAction(nameof(Index));
    }

    // The customer profile of the logged-in user, null for accounts without one
    private async Task<int?> GetCurrentCustomerIdAsync()
    {
        string userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        return await customerService.GetIdByUserIdAsync(userId);
    }

    // Administrators can open every device, customers only their own.
    // A foreign device returns 404, so nobody can find out which ids exist.
    private async Task<bool> CanAccessAsync(int deviceId)
    {
        if (IsAdministrator)
        {
            return true;
        }

        int? ownCustomerId = await GetCurrentCustomerIdAsync();
        return ownCustomerId != null && await deviceService.IsOwnedByAsync(deviceId, ownCustomerId.Value);
    }

    // A customer always saves devices to their own profile, whatever the form sends.
    // An administrator chooses the customer, so the chosen id must exist.
    // Returns false when the user has no customer profile.
    private async Task<bool> SetOwnerAsync(DeviceFormViewModel formModel)
    {
        if (IsAdministrator)
        {
            if (formModel.CustomerId > 0 && !await deviceService.CustomerExistsAsync(formModel.CustomerId))
            {
                ModelState.AddModelError(nameof(formModel.CustomerId), "Избраният клиент не съществува.");
            }

            return true;
        }

        int? ownCustomerId = await GetCurrentCustomerIdAsync();
        if (ownCustomerId == null)
        {
            return false;
        }

        formModel.CustomerId = ownCustomerId.Value;
        ModelState.Remove(nameof(formModel.CustomerId));
        return true;
    }

    // Only administrators see the customer drop-down
    private async Task FillCustomersAsync(DeviceFormViewModel model)
    {
        if (IsAdministrator)
        {
            model.Customers = await deviceService.GetCustomersAsync();
        }
    }
}