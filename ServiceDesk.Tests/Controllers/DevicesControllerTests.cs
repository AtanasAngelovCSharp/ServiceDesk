using Microsoft.AspNetCore.Mvc;
using Moq;
using ServiceDesk.Controllers;
using ServiceDesk.Data.Models.Enums;
using ServiceDesk.Services.Interfaces;
using ServiceDesk.Tests.Infrastructure;
using ServiceDesk.ViewModels.Devices;
using Xunit;

namespace ServiceDesk.Tests.Controllers;

public class DevicesControllerTests
{
    private const string UserId = "user-1";
    private const int OwnCustomerId = 5;

    private readonly Mock<IDeviceService> deviceService = new();
    private readonly Mock<ICustomerService> customerService = new();

    [Fact]
    public async Task Index_Customer_GetsOnlyOwnDevices()
    {
        var controller = CreateController();
        SetOwnCustomer(OwnCustomerId);

        var result = await controller.Index();

        Assert.IsType<ViewResult>(result);
        deviceService.Verify(s => s.GetAllAsync(OwnCustomerId), Times.Once);
    }

    [Fact]
    public async Task Index_UserWithoutProfile_ShowsNoCustomerProfilePage()
    {
        var controller = CreateController();
        SetOwnCustomer(null);

        var result = await controller.Index();

        var view = Assert.IsType<ViewResult>(result);
        Assert.Equal("NoCustomerProfile", view.ViewName);
    }

    [Fact]
    public async Task Details_ForeignDevice_ReturnsNotFound()
    {
        var controller = CreateController();
        SetOwnCustomer(OwnCustomerId);
        deviceService.Setup(s => s.IsOwnedByAsync(4, OwnCustomerId)).ReturnsAsync(false);

        var result = await controller.Details(4);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Create_Customer_SavesDeviceToOwnProfileWhateverTheFormSends()
    {
        var controller = CreateController();
        SetOwnCustomer(OwnCustomerId);
        var model = new DeviceFormViewModel { Type = DeviceType.Laptop, Brand = "Lenovo", Model = "T14", CustomerId = 99 };

        var result = await controller.Create(model);

        Assert.IsType<RedirectToActionResult>(result);
        deviceService.Verify(s => s.CreateAsync(It.Is<DeviceFormViewModel>(m => m.CustomerId == OwnCustomerId)), Times.Once);
    }

    [Fact]
    public async Task Create_AdministratorWithMissingCustomer_ReturnsFormWithError()
    {
        var controller = CreateController(isAdministrator: true);
        deviceService.Setup(s => s.CustomerExistsAsync(99)).ReturnsAsync(false);
        var model = new DeviceFormViewModel { Type = DeviceType.Laptop, Brand = "Lenovo", Model = "T14", CustomerId = 99 };

        var result = await controller.Create(model);

        Assert.IsType<ViewResult>(result);
        Assert.True(controller.ModelState.ContainsKey(nameof(model.CustomerId)));
        deviceService.Verify(s => s.CreateAsync(It.IsAny<DeviceFormViewModel>()), Times.Never);
    }

    [Fact]
    public async Task Edit_ForeignDevice_ReturnsNotFoundWithoutSaving()
    {
        var controller = CreateController();
        SetOwnCustomer(OwnCustomerId);
        deviceService.Setup(s => s.IsOwnedByAsync(4, OwnCustomerId)).ReturnsAsync(false);
        var model = new DeviceFormViewModel { Type = DeviceType.PC, Brand = "Dell", Model = "OptiPlex" };

        var result = await controller.Edit(4, model);

        Assert.IsType<NotFoundResult>(result);
        deviceService.Verify(s => s.EditAsync(It.IsAny<int>(), It.IsAny<DeviceFormViewModel>()), Times.Never);
    }

    [Fact]
    public async Task DeleteConfirmed_DeviceWithRequests_RedirectsBackToDeletePage()
    {
        var controller = CreateController(isAdministrator: true);
        deviceService.Setup(s => s.HasRequestsAsync(4)).ReturnsAsync(true);

        var result = await controller.DeleteConfirmed(4);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(DevicesController.Delete), redirect.ActionName);
        deviceService.Verify(s => s.DeleteAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task DeleteConfirmed_DeviceWithoutRequests_DeletesAndRedirectsToIndex()
    {
        var controller = CreateController(isAdministrator: true);
        deviceService.Setup(s => s.DeleteAsync(4)).ReturnsAsync(true);

        var result = await controller.DeleteConfirmed(4);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(DevicesController.Index), redirect.ActionName);
    }

    private DevicesController CreateController(bool isAdministrator = false)
    {
        return new DevicesController(deviceService.Object, customerService.Object)
            .WithUser(UserId, isAdministrator);
    }

    private void SetOwnCustomer(int? customerId)
    {
        customerService.Setup(s => s.GetIdByUserIdAsync(UserId)).ReturnsAsync(customerId);
    }
}
