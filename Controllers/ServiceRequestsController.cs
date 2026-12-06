using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServiceDesk.Data.Models.Enums;
using ServiceDesk.Common;
using ServiceDesk.Services.Interfaces;
using ServiceDesk.ViewModels.RequestNotes;
using ServiceDesk.ViewModels.ServiceRequests;
using static ServiceDesk.Common.RoleConstants;
using static ServiceDesk.Common.ValidationConstants;

namespace ServiceDesk.Controllers;

[Authorize]
public class ServiceRequestsController : Controller
{
    private readonly IServiceRequestService serviceRequestService;
    private readonly ICustomerService customerService;

    public ServiceRequestsController(IServiceRequestService serviceRequestService, ICustomerService customerService)
    {
        this.serviceRequestService = serviceRequestService;
        this.customerService = customerService;
    }

    private bool IsAdministrator => User.IsInRole(AdministratorRoleName);

    public async Task<IActionResult> Index([FromQuery] ServiceRequestQueryViewModel query)
    {
        int? ownCustomerId = null;

        if (!IsAdministrator)
        {
            ownCustomerId = await GetCurrentCustomerIdAsync();
            if (ownCustomerId == null)
            {
                return View("NoCustomerProfile");
            }
        }

        return View(await serviceRequestService.GetAllAsync(query, ownCustomerId));
    }

    public async Task<IActionResult> Details(int id)
    {
        if (!await CanAccessAsync(id))
        {
            return NotFound();
        }

        var request = await serviceRequestService.GetByIdAsync(id);
        if (request == null)
        {
            return NotFound();
        }

        return View(request);
    }

    public async Task<IActionResult> Create()
    {
        var model = new ServiceRequestFormViewModel();

        if (IsAdministrator)
        {
            model.Devices = await serviceRequestService.GetDevicesAsync();
            model.Technicians = await serviceRequestService.GetTechniciansAsync();
            return View(model);
        }

        int? ownCustomerId = await GetCurrentCustomerIdAsync();
        if (ownCustomerId == null)
        {
            return View("NoCustomerProfile");
        }

        model.Devices = await serviceRequestService.GetDevicesAsync(ownCustomerId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ServiceRequestFormViewModel model)
    {
        int? ownCustomerId = null;

        if (!IsAdministrator)
        {
            ownCustomerId = await GetCurrentCustomerIdAsync();
            if (ownCustomerId == null)
            {
                return View("NoCustomerProfile");
            }

            // A customer only describes the problem. The status, price and technician are set by the staff,
            // so whatever the form sends for them is ignored.
            model.Status = RequestStatus.New;
            model.EstimatedPrice = 0;
            model.TechnicianId = null;
            ModelState.Remove(nameof(model.Status));
            ModelState.Remove(nameof(model.EstimatedPrice));
            ModelState.Remove(nameof(model.TechnicianId));
        }

        // For a customer the device must also be their own
        if (!await serviceRequestService.DeviceExistsAsync(model.DeviceId, ownCustomerId))
        {
            ModelState.AddModelError(nameof(model.DeviceId), "Избраното устройство не съществува.");
        }

        if (model.TechnicianId.HasValue && !await serviceRequestService.TechnicianExistsAsync(model.TechnicianId.Value))
        {
            ModelState.AddModelError(nameof(model.TechnicianId), "Избраният техник не съществува.");
        }

        if (!ModelState.IsValid)
        {
            model.Devices = await serviceRequestService.GetDevicesAsync(ownCustomerId);
            if (IsAdministrator)
            {
                model.Technicians = await serviceRequestService.GetTechniciansAsync();
            }

            return View(model);
        }

        await serviceRequestService.CreateAsync(model);
        TempData[TempDataKeys.SuccessMessage] = "Заявката е създадена.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddNote(int id, [Bind(Prefix = nameof(ServiceRequestDetailsViewModel.NewNote))] RequestNoteFormViewModel noteModel)
    {
        // The same rule as for Details: customers can write only under their own requests
        if (!await CanAccessAsync(id))
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            TempData[TempDataKeys.ErrorMessage] = $"Бележката трябва да е между {NoteContentMinLength} и {NoteContentMaxLength} символа.";
            return RedirectToAction(nameof(Details), new { id });
        }

        string userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        bool success = await serviceRequestService.AddNoteAsync(id, userId, noteModel.Content);
        if (!success)
        {
            return NotFound();
        }

        TempData[TempDataKeys.SuccessMessage] = "Бележката е добавена.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = AdministratorRoleName)]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await serviceRequestService.GetForEditAsync(id);
        if (model == null)
        {
            return NotFound();
        }

        model.Devices = await serviceRequestService.GetDevicesAsync();
        model.Technicians = await serviceRequestService.GetTechniciansAsync();
        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = AdministratorRoleName)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ServiceRequestFormViewModel model)
    {
        if (!await serviceRequestService.DeviceExistsAsync(model.DeviceId))
        {
            ModelState.AddModelError(nameof(model.DeviceId), "Избраното устройство не съществува.");
        }

        if (model.TechnicianId.HasValue && !await serviceRequestService.TechnicianExistsAsync(model.TechnicianId.Value))
        {
            ModelState.AddModelError(nameof(model.TechnicianId), "Избраният техник не съществува.");
        }

        if (!ModelState.IsValid)
        {
            model.Devices = await serviceRequestService.GetDevicesAsync();
            model.Technicians = await serviceRequestService.GetTechniciansAsync();
            return View(model);
        }

        bool success = await serviceRequestService.EditAsync(id, model);
        if (!success)
        {
            return NotFound();
        }

        TempData[TempDataKeys.SuccessMessage] = "Промените са запазени.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = AdministratorRoleName)]
    public async Task<IActionResult> Delete(int id)
    {
        var request = await serviceRequestService.GetByIdAsync(id);
        if (request == null)
        {
            return NotFound();
        }

        return View(request);
    }

    [HttpPost]
    [ActionName("Delete")]
    [Authorize(Roles = AdministratorRoleName)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        bool success = await serviceRequestService.DeleteAsync(id);
        if (!success)
        {
            return NotFound();
        }

        TempData[TempDataKeys.SuccessMessage] = "Заявката е изтрита.";
        return RedirectToAction(nameof(Index));
    }

    // The customer profile of the logged-in user, null for accounts without one
    private async Task<int?> GetCurrentCustomerIdAsync()
    {
        string userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        return await customerService.GetIdByUserIdAsync(userId);
    }

    // Administrators can open every request, customers only the ones for their own devices.
    // A foreign request returns 404, so nobody can find out which ids exist.
    private async Task<bool> CanAccessAsync(int requestId)
    {
        if (IsAdministrator)
        {
            return true;
        }

        int? ownCustomerId = await GetCurrentCustomerIdAsync();
        return ownCustomerId != null && await serviceRequestService.IsOwnedByAsync(requestId, ownCustomerId.Value);
    }
}
