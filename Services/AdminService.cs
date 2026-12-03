using Microsoft.EntityFrameworkCore;
using ServiceDesk.Data;
using ServiceDesk.Data.Models.Enums;
using ServiceDesk.Services.Interfaces;
using ServiceDesk.ViewModels.Admin;
using static ServiceDesk.Common.RoleConstants;

namespace ServiceDesk.Services;

public class AdminService : IAdminService
{
    private readonly ApplicationDbContext context;

    public AdminService(ApplicationDbContext context)
    {
        this.context = context;
    }

    public async Task<AdminDashboardViewModel> GetDashboardAsync()
    {
        var openRequests = context.ServiceRequests
            .Where(sr => sr.Status != RequestStatus.Completed && sr.Status != RequestStatus.Cancelled);

        return new AdminDashboardViewModel
        {
            CustomersCount = await context.Customers.CountAsync(),
            DevicesCount = await context.Devices.CountAsync(),
            TechniciansCount = await context.Technicians.CountAsync(),
            OpenRequestsCount = await openRequests.CountAsync(),
            UnassignedRequestsCount = await openRequests.CountAsync(sr => sr.TechnicianId == null),
            Users = await context.Users
                .AsNoTracking()
                .OrderBy(u => u.FullName)
                .Select(u => new AdminUserViewModel
                {
                    Id = u.Id,
                    FullName = u.FullName,
                    Email = u.Email!,
                    IsAdministrator = context.UserRoles
                        .Any(ur => ur.UserId == u.Id
                                && context.Roles.Any(r => r.Id == ur.RoleId && r.Name == AdministratorRoleName)),
                    HasCustomerProfile = context.Customers.Any(c => c.UserId == u.Id)
                })
                .ToListAsync()
        };
    }
}