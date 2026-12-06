using ServiceDesk.Data;
using ServiceDesk.Data.Models;
using ServiceDesk.Data.Models.Enums;
using ServiceDesk.Services;
using ServiceDesk.Tests.Infrastructure;
using ServiceDesk.ViewModels.Customers;
using Xunit;

namespace ServiceDesk.Tests.Services;

public class CustomerServiceTests
{
    private readonly ApplicationDbContext context;
    private readonly CustomerService customerService;

    public CustomerServiceTests()
    {
        context = TestDbContextFactory.Create();
        customerService = new CustomerService(context);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsCustomersOrderedByNameWithDevicesCount()
    {
        var ivan = await AddCustomerAsync("Иван Иванов");
        await AddCustomerAsync("Георги Георгиев");
        await AddDeviceAsync(ivan.Id);
        await AddDeviceAsync(ivan.Id);

        var result = (await customerService.GetAllAsync()).ToList();

        Assert.Equal(2, result.Count);
        Assert.Equal("Георги Георгиев", result[0].FullName);
        Assert.Equal(0, result[0].DevicesCount);
        Assert.Equal("Иван Иванов", result[1].FullName);
        Assert.Equal(2, result[1].DevicesCount);
    }

    [Fact]
    public async Task GetByIdAsync_ExistingId_ReturnsDetailsWithDevices()
    {
        var customer = await AddCustomerAsync("Иван Иванов");
        await AddDeviceAsync(customer.Id, "HP", "LaserJet");

        var result = await customerService.GetByIdAsync(customer.Id);

        Assert.NotNull(result);
        Assert.Equal("Иван Иванов", result.FullName);
        var device = Assert.Single(result.Devices);
        Assert.Equal("HP", device.Brand);
    }

    [Fact]
    public async Task GetByIdAsync_MissingId_ReturnsNull()
    {
        var result = await customerService.GetByIdAsync(999);

        Assert.Null(result);
    }

    [Fact]
    public async Task CreateAsync_AddsCustomer()
    {
        var model = new CustomerFormViewModel
        {
            FullName = "Мария Петрова",
            PhoneNumber = "0888123456",
            Email = "maria@test.bg",
            Address = "София"
        };

        await customerService.CreateAsync(model);

        var customer = Assert.Single(context.Customers);
        Assert.Equal("Мария Петрова", customer.FullName);
        Assert.Equal("София", customer.Address);
        Assert.Null(customer.UserId);
    }

    [Fact]
    public async Task CreateForUserAsync_LinksCustomerToUser()
    {
        await customerService.CreateForUserAsync("user-1", "Мария Петрова", "0888123456", "maria@test.bg");

        var customer = Assert.Single(context.Customers);
        Assert.Equal("user-1", customer.UserId);
        Assert.Equal("maria@test.bg", customer.Email);
    }

    [Fact]
    public async Task GetForEditAsync_ExistingId_ReturnsFilledForm()
    {
        var customer = await AddCustomerAsync("Иван Иванов");

        var result = await customerService.GetForEditAsync(customer.Id);

        Assert.NotNull(result);
        Assert.Equal("Иван Иванов", result.FullName);
        Assert.Equal(customer.PhoneNumber, result.PhoneNumber);
    }

    [Fact]
    public async Task GetForEditAsync_MissingId_ReturnsNull()
    {
        var result = await customerService.GetForEditAsync(999);

        Assert.Null(result);
    }

    [Fact]
    public async Task EditAsync_ExistingId_UpdatesCustomer()
    {
        var customer = await AddCustomerAsync("Иван Иванов");
        var model = new CustomerFormViewModel
        {
            FullName = "Иван Петров",
            PhoneNumber = "0899000000",
            Address = "Пловдив"
        };

        bool success = await customerService.EditAsync(customer.Id, model);

        Assert.True(success);
        var edited = await context.Customers.FindAsync(customer.Id);
        Assert.Equal("Иван Петров", edited!.FullName);
        Assert.Equal("Пловдив", edited.Address);
    }

    [Fact]
    public async Task EditAsync_MissingId_ReturnsFalse()
    {
        var model = new CustomerFormViewModel { FullName = "Иван Петров", PhoneNumber = "0899000000" };

        bool success = await customerService.EditAsync(999, model);

        Assert.False(success);
    }

    [Fact]
    public async Task HasDevicesAsync_ReturnsWhetherCustomerHasDevices()
    {
        var withDevice = await AddCustomerAsync("Иван Иванов");
        var withoutDevice = await AddCustomerAsync("Георги Георгиев");
        await AddDeviceAsync(withDevice.Id);

        Assert.True(await customerService.HasDevicesAsync(withDevice.Id));
        Assert.False(await customerService.HasDevicesAsync(withoutDevice.Id));
    }

    [Fact]
    public async Task DeleteAsync_CustomerWithoutDevices_RemovesCustomer()
    {
        var customer = await AddCustomerAsync("Иван Иванов");

        bool success = await customerService.DeleteAsync(customer.Id);

        Assert.True(success);
        Assert.Empty(context.Customers);
    }

    [Fact]
    public async Task DeleteAsync_CustomerWithDevices_KeepsCustomer()
    {
        var customer = await AddCustomerAsync("Иван Иванов");
        await AddDeviceAsync(customer.Id);

        bool success = await customerService.DeleteAsync(customer.Id);

        Assert.False(success);
        Assert.Single(context.Customers);
    }

    [Fact]
    public async Task DeleteAsync_MissingId_ReturnsFalse()
    {
        bool success = await customerService.DeleteAsync(999);

        Assert.False(success);
    }

    [Fact]
    public async Task GetIdByUserIdAsync_LinkedUser_ReturnsCustomerId()
    {
        var customer = await AddCustomerAsync("Мария Петрова", "user-1");

        int? result = await customerService.GetIdByUserIdAsync("user-1");

        Assert.Equal(customer.Id, result);
    }

    [Fact]
    public async Task GetIdByUserIdAsync_UserWithoutProfile_ReturnsNull()
    {
        await AddCustomerAsync("Мария Петрова", "user-1");

        int? result = await customerService.GetIdByUserIdAsync("user-2");

        Assert.Null(result);
    }

    private async Task<Customer> AddCustomerAsync(string fullName, string? userId = null)
    {
        var customer = new Customer { FullName = fullName, PhoneNumber = "0888000000", UserId = userId };
        context.Customers.Add(customer);
        await context.SaveChangesAsync();
        return customer;
    }

    private async Task AddDeviceAsync(int customerId, string brand = "Dell", string model = "OptiPlex")
    {
        context.Devices.Add(new Device
        {
            Type = DeviceType.PC,
            Brand = brand,
            Model = model,
            CustomerId = customerId
        });
        await context.SaveChangesAsync();
    }
}
