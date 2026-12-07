using ServiceDesk.Data;
using ServiceDesk.Data.Models;
using ServiceDesk.Data.Models.Enums;
using ServiceDesk.Services;
using ServiceDesk.Tests.Infrastructure;
using ServiceDesk.ViewModels.Technicians;
using Xunit;

namespace ServiceDesk.Tests.Services;

public class TechnicianServiceTests
{
    private readonly ApplicationDbContext context;
    private readonly TechnicianService technicianService;
    private readonly Device device;

    public TechnicianServiceTests()
    {
        context = TestDbContextFactory.Create();
        technicianService = new TechnicianService(context);

        var customer = new Customer { FullName = "Иван Иванов", PhoneNumber = "0888000000" };
        device = new Device { Type = DeviceType.PC, Brand = "Dell", Model = "OptiPlex", Customer = customer };
        context.AddRange(customer, device);
        context.SaveChanges();
    }

    [Fact]
    public async Task GetAllAsync_CountsOnlyActiveRequests()
    {
        var technician = await AddTechnicianAsync("Петър Петров");
        await AddRequestAsync(technician.Id, RequestStatus.InProgress);
        await AddRequestAsync(technician.Id, RequestStatus.Completed);
        await AddRequestAsync(technician.Id, RequestStatus.Cancelled);

        var result = Assert.Single(await technicianService.GetAllAsync());

        Assert.Equal("Петър Петров", result.FullName);
        Assert.Equal(1, result.ActiveRequestsCount);
    }

    [Fact]
    public async Task CreateAsync_AddsTechnician()
    {
        var model = new TechnicianFormViewModel { FullName = "Петър Петров", Specialization = "Принтери", PhoneNumber = "0888111111" };

        await technicianService.CreateAsync(model);

        var technician = Assert.Single(context.Technicians);
        Assert.Equal("Принтери", technician.Specialization);
    }

    [Fact]
    public async Task GetByIdAsync_ExistingId_ReturnsDetailsWithRequests()
    {
        var technician = await AddTechnicianAsync("Петър Петров");
        await AddRequestAsync(technician.Id, RequestStatus.InProgress);

        var result = await technicianService.GetByIdAsync(technician.Id);

        Assert.NotNull(result);
        var request = Assert.Single(result.Requests);
        Assert.Equal("Dell OptiPlex", request.Device);
        Assert.Equal("Петър Петров", request.TechnicianName);
    }

    [Fact]
    public async Task GetByIdAsync_MissingId_ReturnsNull()
    {
        Assert.Null(await technicianService.GetByIdAsync(999));
    }

    [Fact]
    public async Task GetForEditAsync_ExistingId_ReturnsFilledForm()
    {
        var technician = await AddTechnicianAsync("Петър Петров");

        var result = await technicianService.GetForEditAsync(technician.Id);

        Assert.NotNull(result);
        Assert.Equal("Петър Петров", result.FullName);
    }

    [Fact]
    public async Task EditAsync_ExistingId_UpdatesTechnician()
    {
        var technician = await AddTechnicianAsync("Петър Петров");
        var model = new TechnicianFormViewModel { FullName = "Петър Иванов", Specialization = "Лаптопи", PhoneNumber = "0899111111" };

        bool success = await technicianService.EditAsync(technician.Id, model);

        Assert.True(success);
        Assert.Equal("Петър Иванов", (await context.Technicians.FindAsync(technician.Id))!.FullName);
    }

    [Fact]
    public async Task EditAsync_MissingId_ReturnsFalse()
    {
        var model = new TechnicianFormViewModel { FullName = "Петър Иванов", PhoneNumber = "0899111111" };

        Assert.False(await technicianService.EditAsync(999, model));
    }

    [Fact]
    public async Task DeleteAsync_TechnicianWithRequests_KeepsTheRequestsUnassigned()
    {
        var technician = await AddTechnicianAsync("Петър Петров");
        var request = await AddRequestAsync(technician.Id, RequestStatus.InProgress);

        bool success = await technicianService.DeleteAsync(technician.Id);

        Assert.True(success);
        Assert.Empty(context.Technicians);
        var kept = Assert.Single(context.ServiceRequests);
        Assert.Equal(request.Id, kept.Id);
        Assert.Null(kept.TechnicianId);
    }

    [Fact]
    public async Task DeleteAsync_MissingId_ReturnsFalse()
    {
        Assert.False(await technicianService.DeleteAsync(999));
    }

    private async Task<Technician> AddTechnicianAsync(string fullName)
    {
        var technician = new Technician { FullName = fullName, PhoneNumber = "0888111111" };
        context.Technicians.Add(technician);
        await context.SaveChangesAsync();
        return technician;
    }

    private async Task<ServiceRequest> AddRequestAsync(int technicianId, RequestStatus status)
    {
        var request = new ServiceRequest
        {
            Title = "Не работи",
            ProblemDescription = "Устройството не се включва.",
            Status = status,
            CreatedOn = DateTime.Now,
            DeviceId = device.Id,
            TechnicianId = technicianId
        };
        context.ServiceRequests.Add(request);
        await context.SaveChangesAsync();
        return request;
    }
}
