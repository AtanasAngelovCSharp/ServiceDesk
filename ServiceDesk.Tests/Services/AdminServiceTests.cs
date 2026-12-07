using Microsoft.AspNetCore.Identity;
using ServiceDesk.Data;
using ServiceDesk.Data.Models;
using ServiceDesk.Data.Models.Enums;
using ServiceDesk.Services;
using ServiceDesk.Tests.Infrastructure;
using Xunit;
using static ServiceDesk.Common.RoleConstants;

namespace ServiceDesk.Tests.Services;

public class AdminServiceTests
{
    private readonly ApplicationDbContext context;
    private readonly AdminService adminService;

    public AdminServiceTests()
    {
        context = TestDbContextFactory.Create();
        adminService = new AdminService(context);
    }

    [Fact]
    public async Task GetDashboardAsync_CountsOpenAndUnassignedRequests()
    {
        var customer = new Customer { FullName = "Иван Иванов", PhoneNumber = "0888000000" };
        var device = new Device { Type = DeviceType.PC, Brand = "Dell", Model = "OptiPlex", Customer = customer };
        var technician = new Technician { FullName = "Петър Петров", PhoneNumber = "0888111111" };
        context.AddRange(customer, device, technician);
        context.ServiceRequests.AddRange(
            CreateRequest(device, RequestStatus.New, null),
            CreateRequest(device, RequestStatus.InProgress, technician),
            CreateRequest(device, RequestStatus.Completed, null));
        await context.SaveChangesAsync();

        var result = await adminService.GetDashboardAsync();

        Assert.Equal(1, result.CustomersCount);
        Assert.Equal(1, result.DevicesCount);
        Assert.Equal(1, result.TechniciansCount);
        Assert.Equal(2, result.OpenRequestsCount);
        Assert.Equal(1, result.UnassignedRequestsCount);
    }

    [Fact]
    public async Task GetDashboardAsync_ShowsRolesAndCustomerProfiles()
    {
        var admin = new ApplicationUser { UserName = "admin@test.bg", Email = "admin@test.bg", FullName = "Администратор" };
        var maria = new ApplicationUser { UserName = "maria@test.bg", Email = "maria@test.bg", FullName = "Мария Петрова" };
        var role = new IdentityRole(AdministratorRoleName);
        context.AddRange(admin, maria, role);
        context.UserRoles.Add(new IdentityUserRole<string> { UserId = admin.Id, RoleId = role.Id });
        context.Customers.Add(new Customer { FullName = "Мария Петрова", PhoneNumber = "0888000000", UserId = maria.Id });
        await context.SaveChangesAsync();

        var users = (await adminService.GetDashboardAsync()).Users.ToList();

        Assert.Equal(2, users.Count);
        var adminRow = users.Single(u => u.Email == "admin@test.bg");
        var mariaRow = users.Single(u => u.Email == "maria@test.bg");
        Assert.True(adminRow.IsAdministrator);
        Assert.False(adminRow.HasCustomerProfile);
        Assert.False(mariaRow.IsAdministrator);
        Assert.True(mariaRow.HasCustomerProfile);
    }

    private static ServiceRequest CreateRequest(Device device, RequestStatus status, Technician? technician)
    {
        return new ServiceRequest
        {
            Title = "Не работи",
            ProblemDescription = "Устройството не се включва.",
            Status = status,
            CreatedOn = DateTime.Now,
            Device = device,
            Technician = technician
        };
    }
}
