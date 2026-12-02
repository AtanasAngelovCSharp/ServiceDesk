using Microsoft.AspNetCore.Mvc;
using ServiceDesk.Services.Interfaces;

namespace ServiceDesk.Controllers;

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
}