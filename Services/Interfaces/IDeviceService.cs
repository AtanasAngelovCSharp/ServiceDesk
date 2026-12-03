using Microsoft.AspNetCore.Mvc.Rendering;
using ServiceDesk.ViewModels.Devices;

namespace ServiceDesk.Services.Interfaces;

public interface IDeviceService
{
    Task<IEnumerable<DeviceIndexViewModel>> GetAllAsync(int? customerId = null);
    Task<DeviceDetailsViewModel?> GetByIdAsync(int id);
    Task CreateAsync(DeviceFormViewModel model);
    Task<DeviceFormViewModel?> GetForEditAsync(int id);
    Task<bool> EditAsync(int id, DeviceFormViewModel model);
    Task<bool> HasRequestsAsync(int id);
    Task<bool> DeleteAsync(int id);
    Task<IEnumerable<SelectListItem>> GetCustomersAsync();
    Task<bool> CustomerExistsAsync(int id);
    Task<bool> IsOwnedByAsync(int deviceId, int customerId);
}