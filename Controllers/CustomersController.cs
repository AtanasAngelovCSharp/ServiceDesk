using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServiceDesk.Common;
using ServiceDesk.Services.Interfaces;
using ServiceDesk.ViewModels.Customers;

namespace ServiceDesk.Controllers;

[Authorize(Roles = RoleConstants.AdministratorRoleName)]
public class CustomersController : Controller
{
    private readonly ICustomerService customerService;

    public CustomersController(ICustomerService customerService)
    {
        this.customerService = customerService;
    }

    public async Task<IActionResult> Index()
    {
        var customers = await customerService.GetAllAsync();
        return View(customers);
    }

    public async Task<IActionResult> Details(int id)
    {
        var customer = await customerService.GetByIdAsync(id);
        if (customer == null)
        {
            return NotFound();
        }

        return View(customer);
    }

    public IActionResult Create()
    {
        return View(new CustomerFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CustomerFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        await customerService.CreateAsync(model);
        TempData[TempDataKeys.SuccessMessage] = "Клиентът е добавен.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var model = await customerService.GetForEditAsync(id);
        if (model == null)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CustomerFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        bool success = await customerService.EditAsync(id, model);
        if (!success)
        {
            return NotFound();
        }

        TempData[TempDataKeys.SuccessMessage] = "Промените са запазени.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var customer = await customerService.GetByIdAsync(id);
        if (customer == null)
        {
            return NotFound();
        }

        return View(customer);
    }

    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        // A customer with devices cannot be deleted, the page explains why
        if (await customerService.HasDevicesAsync(id))
        {
            return RedirectToAction(nameof(Delete), new { id });
        }

        bool success = await customerService.DeleteAsync(id);
        if (!success)
        {
            return NotFound();
        }

        TempData[TempDataKeys.SuccessMessage] = "Клиентът е изтрит.";
        return RedirectToAction(nameof(Index));
    }
}