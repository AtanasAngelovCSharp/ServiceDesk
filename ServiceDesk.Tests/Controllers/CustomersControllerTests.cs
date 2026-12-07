using Microsoft.AspNetCore.Mvc;
using Moq;
using ServiceDesk.Controllers;
using ServiceDesk.Services.Interfaces;
using ServiceDesk.Tests.Infrastructure;
using ServiceDesk.ViewModels.Customers;
using Xunit;

namespace ServiceDesk.Tests.Controllers;

public class CustomersControllerTests
{
    private readonly Mock<ICustomerService> customerService = new();
    private readonly CustomersController controller;

    public CustomersControllerTests()
    {
        controller = new CustomersController(customerService.Object).WithUser("admin-1", isAdministrator: true);
    }

    [Fact]
    public async Task Details_MissingCustomer_ReturnsNotFound()
    {
        var result = await controller.Details(999);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Create_InvalidForm_ReturnsTheSameForm()
    {
        controller.ModelState.AddModelError("FullName", "Името е задължително.");
        var model = new CustomerFormViewModel();

        var result = await controller.Create(model);

        var view = Assert.IsType<ViewResult>(result);
        Assert.Same(model, view.Model);
        customerService.Verify(s => s.CreateAsync(It.IsAny<CustomerFormViewModel>()), Times.Never);
    }

    [Fact]
    public async Task Create_ValidForm_SavesAndRedirectsToIndex()
    {
        var model = new CustomerFormViewModel { FullName = "Иван Иванов", PhoneNumber = "0888000000" };

        var result = await controller.Create(model);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(CustomersController.Index), redirect.ActionName);
        customerService.Verify(s => s.CreateAsync(model), Times.Once);
    }

    [Fact]
    public async Task Edit_MissingCustomer_ReturnsNotFound()
    {
        var model = new CustomerFormViewModel { FullName = "Иван Иванов", PhoneNumber = "0888000000" };
        customerService.Setup(s => s.EditAsync(999, model)).ReturnsAsync(false);

        var result = await controller.Edit(999, model);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task DeleteConfirmed_CustomerWithDevices_RedirectsBackToDeletePage()
    {
        customerService.Setup(s => s.HasDevicesAsync(1)).ReturnsAsync(true);

        var result = await controller.DeleteConfirmed(1);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(CustomersController.Delete), redirect.ActionName);
        customerService.Verify(s => s.DeleteAsync(It.IsAny<int>()), Times.Never);
    }
}
