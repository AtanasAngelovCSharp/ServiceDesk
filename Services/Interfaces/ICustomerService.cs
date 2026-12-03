using ServiceDesk.ViewModels.Customers;

namespace ServiceDesk.Services.Interfaces;

public interface ICustomerService
{
    Task<IEnumerable<CustomerIndexViewModel>> GetAllAsync();
    Task<CustomerDetailsViewModel?> GetByIdAsync(int id);
    Task CreateAsync(CustomerFormViewModel model);
    Task CreateForUserAsync(string userId, string fullName, string phoneNumber, string email);
    Task<CustomerFormViewModel?> GetForEditAsync(int id);
    Task<bool> EditAsync(int id, CustomerFormViewModel model);
    Task<bool> HasDevicesAsync(int id);
    Task<bool> DeleteAsync(int id);
    Task<int?> GetIdByUserIdAsync(string userId);
}