using ServiceDesk.Data;
using ServiceDesk.Data.Models;
using ServiceDesk.Data.Models.Enums;
using ServiceDesk.Services;
using ServiceDesk.Tests.Infrastructure;
using ServiceDesk.ViewModels.Devices;
using Xunit;

namespace ServiceDesk.Tests.Services;

public class DeviceServiceTests
{
    private readonly ApplicationDbContext context;
    private readonly DeviceService deviceService;

    public DeviceServiceTests()
    {
        context = TestDbContextFactory.Create();
        deviceService = new DeviceService(context);
    }

    [Fact]
    public async Task GetAllAsync_WithoutCustomer_ReturnsAllDevicesOrderedByBrand()
    {
        var ivan = await AddCustomerAsync("Иван Иванов");
        var maria = await AddCustomerAsync("Мария Петрова");
        await AddDeviceAsync(ivan.Id, "Lenovo");
        await AddDeviceAsync(maria.Id, "Dell");

        var result = (await deviceService.GetAllAsync()).ToList();

        Assert.Equal(2, result.Count);
        Assert.Equal("Dell", result[0].Brand);
        Assert.Equal("Мария Петрова", result[0].CustomerName);
        Assert.Equal("Lenovo", result[1].Brand);
    }

    [Fact]
    public async Task GetAllAsync_WithCustomer_ReturnsOnlyOwnDevices()
    {
        var ivan = await AddCustomerAsync("Иван Иванов");
        var maria = await AddCustomerAsync("Мария Петрова");
        await AddDeviceAsync(ivan.Id, "Lenovo");
        await AddDeviceAsync(maria.Id, "Dell");

        var result = await deviceService.GetAllAsync(maria.Id);

        var device = Assert.Single(result);
        Assert.Equal("Dell", device.Brand);
    }

    [Fact]
    public async Task GetAllAsync_CountsRequestsOfEachDevice()
    {
        var customer = await AddCustomerAsync("Иван Иванов");
        var device = await AddDeviceAsync(customer.Id);
        await AddRequestAsync(device.Id);
        await AddRequestAsync(device.Id);

        var result = Assert.Single(await deviceService.GetAllAsync());

        Assert.Equal(2, result.RequestsCount);
    }

    [Fact]
    public async Task GetByIdAsync_ExistingId_ReturnsDetailsWithRequests()
    {
        var customer = await AddCustomerAsync("Иван Иванов");
        var device = await AddDeviceAsync(customer.Id, "HP", "LaserJet");
        await AddRequestAsync(device.Id, "Засяда хартия");

        var result = await deviceService.GetByIdAsync(device.Id);

        Assert.NotNull(result);
        Assert.Equal("HP", result.Brand);
        Assert.Equal(customer.Id, result.CustomerId);
        Assert.Equal("Иван Иванов", result.CustomerName);
        var request = Assert.Single(result.Requests);
        Assert.Equal("Засяда хартия", request.Title);
        Assert.Equal("HP LaserJet", request.Device);
    }

    [Fact]
    public async Task GetByIdAsync_MissingId_ReturnsNull()
    {
        var result = await deviceService.GetByIdAsync(999);

        Assert.Null(result);
    }

    [Fact]
    public async Task CreateAsync_AddsDeviceToCustomer()
    {
        var customer = await AddCustomerAsync("Иван Иванов");
        var model = new DeviceFormViewModel
        {
            Type = DeviceType.Laptop,
            Brand = "Lenovo",
            Model = "ThinkPad T14",
            SerialNumber = "SN123",
            CustomerId = customer.Id
        };

        await deviceService.CreateAsync(model);

        var device = Assert.Single(context.Devices);
        Assert.Equal(DeviceType.Laptop, device.Type);
        Assert.Equal("ThinkPad T14", device.Model);
        Assert.Equal(customer.Id, device.CustomerId);
    }

    [Fact]
    public async Task GetForEditAsync_ExistingId_ReturnsFilledForm()
    {
        var customer = await AddCustomerAsync("Иван Иванов");
        var device = await AddDeviceAsync(customer.Id, "HP", "LaserJet");

        var result = await deviceService.GetForEditAsync(device.Id);

        Assert.NotNull(result);
        Assert.Equal("HP", result.Brand);
        Assert.Equal(customer.Id, result.CustomerId);
    }

    [Fact]
    public async Task GetForEditAsync_MissingId_ReturnsNull()
    {
        var result = await deviceService.GetForEditAsync(999);

        Assert.Null(result);
    }

    [Fact]
    public async Task EditAsync_ExistingId_UpdatesDevice()
    {
        var ivan = await AddCustomerAsync("Иван Иванов");
        var maria = await AddCustomerAsync("Мария Петрова");
        var device = await AddDeviceAsync(ivan.Id, "HP", "LaserJet");
        var model = new DeviceFormViewModel
        {
            Type = DeviceType.Printer,
            Brand = "Canon",
            Model = "i-SENSYS",
            CustomerId = maria.Id
        };

        bool success = await deviceService.EditAsync(device.Id, model);

        Assert.True(success);
        var edited = await context.Devices.FindAsync(device.Id);
        Assert.Equal("Canon", edited!.Brand);
        Assert.Equal(maria.Id, edited.CustomerId);
    }

    [Fact]
    public async Task EditAsync_MissingId_ReturnsFalse()
    {
        var model = new DeviceFormViewModel { Type = DeviceType.PC, Brand = "Dell", Model = "OptiPlex", CustomerId = 1 };

        bool success = await deviceService.EditAsync(999, model);

        Assert.False(success);
    }

    [Fact]
    public async Task DeleteAsync_DeviceWithoutRequests_RemovesDevice()
    {
        var customer = await AddCustomerAsync("Иван Иванов");
        var device = await AddDeviceAsync(customer.Id);

        bool success = await deviceService.DeleteAsync(device.Id);

        Assert.True(success);
        Assert.Empty(context.Devices);
    }

    [Fact]
    public async Task DeleteAsync_DeviceWithRequests_KeepsDevice()
    {
        var customer = await AddCustomerAsync("Иван Иванов");
        var device = await AddDeviceAsync(customer.Id);
        await AddRequestAsync(device.Id);

        bool success = await deviceService.DeleteAsync(device.Id);

        Assert.False(success);
        Assert.True(await deviceService.HasRequestsAsync(device.Id));
        Assert.Single(context.Devices);
    }

    [Fact]
    public async Task DeleteAsync_MissingId_ReturnsFalse()
    {
        bool success = await deviceService.DeleteAsync(999);

        Assert.False(success);
    }

    [Fact]
    public async Task GetCustomersAsync_ReturnsNamesWithPhonesOrderedByName()
    {
        var ivan = await AddCustomerAsync("Иван Иванов");
        await AddCustomerAsync("Георги Георгиев");

        var result = (await deviceService.GetCustomersAsync()).ToList();

        Assert.Equal(2, result.Count);
        Assert.Equal("Георги Георгиев (0888000000)", result[0].Text);
        Assert.Equal(ivan.Id.ToString(), result[1].Value);
    }

    [Fact]
    public async Task CustomerExistsAsync_ReturnsWhetherCustomerExists()
    {
        var customer = await AddCustomerAsync("Иван Иванов");

        Assert.True(await deviceService.CustomerExistsAsync(customer.Id));
        Assert.False(await deviceService.CustomerExistsAsync(999));
    }

    [Fact]
    public async Task IsOwnedByAsync_OwnDevice_ReturnsTrue()
    {
        var customer = await AddCustomerAsync("Иван Иванов");
        var device = await AddDeviceAsync(customer.Id);

        Assert.True(await deviceService.IsOwnedByAsync(device.Id, customer.Id));
    }

    [Fact]
    public async Task IsOwnedByAsync_ForeignDevice_ReturnsFalse()
    {
        var ivan = await AddCustomerAsync("Иван Иванов");
        var maria = await AddCustomerAsync("Мария Петрова");
        var device = await AddDeviceAsync(ivan.Id);

        Assert.False(await deviceService.IsOwnedByAsync(device.Id, maria.Id));
    }

    private async Task<Customer> AddCustomerAsync(string fullName)
    {
        var customer = new Customer { FullName = fullName, PhoneNumber = "0888000000" };
        context.Customers.Add(customer);
        await context.SaveChangesAsync();
        return customer;
    }

    private async Task<Device> AddDeviceAsync(int customerId, string brand = "Dell", string model = "OptiPlex")
    {
        var device = new Device { Type = DeviceType.PC, Brand = brand, Model = model, CustomerId = customerId };
        context.Devices.Add(device);
        await context.SaveChangesAsync();
        return device;
    }

    private async Task AddRequestAsync(int deviceId, string title = "Не работи")
    {
        context.ServiceRequests.Add(new ServiceRequest
        {
            Title = title,
            ProblemDescription = "Устройството не се включва.",
            Status = RequestStatus.New,
            CreatedOn = DateTime.Now,
            DeviceId = deviceId
        });
        await context.SaveChangesAsync();
    }
}
