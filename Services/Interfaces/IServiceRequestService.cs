using Microsoft.AspNetCore.Mvc.Rendering;
using ServiceDesk.Data.Models.Enums;
using ServiceDesk.ViewModels.Home;
using ServiceDesk.ViewModels.ServiceRequests;

namespace ServiceDesk.Services.Interfaces;

public interface IServiceRequestService
{
    Task<IEnumerable<ServiceRequestIndexViewModel>> GetAllAsync(
        int? customerId = null, string? searchTerm = null, RequestStatus? status = null);
    Task<ServiceRequestDetailsViewModel?> GetByIdAsync(int id);
    Task<IEnumerable<SelectListItem>> GetDevicesAsync(int? customerId = null);
    Task<IEnumerable<SelectListItem>> GetTechniciansAsync();
    Task CreateAsync(ServiceRequestFormViewModel model);
    Task<ServiceRequestFormViewModel?> GetForEditAsync(int id);
    Task<bool> EditAsync(int id, ServiceRequestFormViewModel model);
    Task<bool> DeleteAsync(int id);
    Task<HomeIndexViewModel> GetDashboardAsync();
    Task<bool> DeviceExistsAsync(int id, int? customerId = null);
    Task<bool> TechnicianExistsAsync(int id);
    Task<bool> IsOwnedByAsync(int requestId, int customerId);
    Task<bool> AddNoteAsync(int requestId, string authorId, string content);
}