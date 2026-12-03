using ServiceDesk.ViewModels.Admin;

namespace ServiceDesk.Services.Interfaces;

public interface IAdminService
{
    Task<AdminDashboardViewModel> GetDashboardAsync();
}