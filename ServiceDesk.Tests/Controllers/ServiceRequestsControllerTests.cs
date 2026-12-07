using Microsoft.AspNetCore.Mvc;
using Moq;
using ServiceDesk.Common;
using ServiceDesk.Controllers;
using ServiceDesk.Data.Models.Enums;
using ServiceDesk.Services.Interfaces;
using ServiceDesk.Tests.Infrastructure;
using ServiceDesk.ViewModels.RequestNotes;
using ServiceDesk.ViewModels.ServiceRequests;
using Xunit;

namespace ServiceDesk.Tests.Controllers;

public class ServiceRequestsControllerTests
{
    private const string UserId = "user-1";
    private const int OwnCustomerId = 5;

    private readonly Mock<IServiceRequestService> serviceRequestService = new();
    private readonly Mock<ICustomerService> customerService = new();

    [Fact]
    public async Task Index_Administrator_GetsAllRequests()
    {
        var controller = CreateController(isAdministrator: true);
        var query = new ServiceRequestQueryViewModel();
        serviceRequestService.Setup(s => s.GetAllAsync(query, null)).ReturnsAsync(query);

        var result = await controller.Index(query);

        var view = Assert.IsType<ViewResult>(result);
        Assert.Same(query, view.Model);
        customerService.Verify(s => s.GetIdByUserIdAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Index_Customer_GetsOnlyOwnRequests()
    {
        var controller = CreateController();
        SetOwnCustomer(OwnCustomerId);
        var query = new ServiceRequestQueryViewModel();
        serviceRequestService.Setup(s => s.GetAllAsync(query, OwnCustomerId)).ReturnsAsync(query);

        var result = await controller.Index(query);

        Assert.IsType<ViewResult>(result);
        serviceRequestService.Verify(s => s.GetAllAsync(query, OwnCustomerId), Times.Once);
    }

    [Fact]
    public async Task Index_UserWithoutProfile_ShowsNoCustomerProfilePage()
    {
        var controller = CreateController();
        SetOwnCustomer(null);

        var result = await controller.Index(new ServiceRequestQueryViewModel());

        var view = Assert.IsType<ViewResult>(result);
        Assert.Equal("NoCustomerProfile", view.ViewName);
    }

    [Fact]
    public async Task Details_ForeignRequest_ReturnsNotFound()
    {
        var controller = CreateController();
        SetOwnCustomer(OwnCustomerId);
        serviceRequestService.Setup(s => s.IsOwnedByAsync(10, OwnCustomerId)).ReturnsAsync(false);

        var result = await controller.Details(10);

        Assert.IsType<NotFoundResult>(result);
        serviceRequestService.Verify(s => s.GetByIdAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task Details_OwnRequest_ReturnsView()
    {
        var controller = CreateController();
        SetOwnCustomer(OwnCustomerId);
        var details = new ServiceRequestDetailsViewModel { Id = 10 };
        serviceRequestService.Setup(s => s.IsOwnedByAsync(10, OwnCustomerId)).ReturnsAsync(true);
        serviceRequestService.Setup(s => s.GetByIdAsync(10)).ReturnsAsync(details);

        var result = await controller.Details(10);

        var view = Assert.IsType<ViewResult>(result);
        Assert.Same(details, view.Model);
    }

    [Fact]
    public async Task Details_AdministratorMissingRequest_ReturnsNotFound()
    {
        var controller = CreateController(isAdministrator: true);

        var result = await controller.Details(999);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Create_Customer_IgnoresStatusPriceAndTechnicianFromTheForm()
    {
        var controller = CreateController();
        SetOwnCustomer(OwnCustomerId);
        serviceRequestService.Setup(s => s.DeviceExistsAsync(3, OwnCustomerId)).ReturnsAsync(true);
        var model = new ServiceRequestFormViewModel
        {
            Title = "Не се включва",
            ProblemDescription = "Устройството не се включва.",
            DeviceId = 3,
            Status = RequestStatus.Completed,
            EstimatedPrice = 1,
            TechnicianId = 7
        };

        var result = await controller.Create(model);

        Assert.IsType<RedirectToActionResult>(result);
        serviceRequestService.Verify(s => s.CreateAsync(It.Is<ServiceRequestFormViewModel>(m =>
            m.Status == RequestStatus.New && m.EstimatedPrice == 0 && m.TechnicianId == null)), Times.Once);
        Assert.Equal("Заявката е създадена.", controller.TempData[TempDataKeys.SuccessMessage]);
    }

    [Fact]
    public async Task Create_CustomerWithForeignDevice_ReturnsFormWithError()
    {
        var controller = CreateController();
        SetOwnCustomer(OwnCustomerId);
        serviceRequestService.Setup(s => s.DeviceExistsAsync(3, OwnCustomerId)).ReturnsAsync(false);
        var model = new ServiceRequestFormViewModel { Title = "Не се включва", ProblemDescription = "Описание.", DeviceId = 3 };

        var result = await controller.Create(model);

        Assert.IsType<ViewResult>(result);
        Assert.True(controller.ModelState.ContainsKey(nameof(model.DeviceId)));
        serviceRequestService.Verify(s => s.CreateAsync(It.IsAny<ServiceRequestFormViewModel>()), Times.Never);
    }

    [Fact]
    public async Task Create_AdministratorWithMissingTechnician_ReturnsFormWithError()
    {
        var controller = CreateController(isAdministrator: true);
        serviceRequestService.Setup(s => s.DeviceExistsAsync(3, null)).ReturnsAsync(true);
        serviceRequestService.Setup(s => s.TechnicianExistsAsync(99)).ReturnsAsync(false);
        var model = new ServiceRequestFormViewModel { Title = "Не се включва", ProblemDescription = "Описание.", DeviceId = 3, TechnicianId = 99 };

        var result = await controller.Create(model);

        Assert.IsType<ViewResult>(result);
        Assert.True(controller.ModelState.ContainsKey(nameof(model.TechnicianId)));
    }

    [Fact]
    public async Task AddNote_ValidNote_SavesItWithTheLoggedInUserAsAuthor()
    {
        var controller = CreateController();
        SetOwnCustomer(OwnCustomerId);
        serviceRequestService.Setup(s => s.IsOwnedByAsync(10, OwnCustomerId)).ReturnsAsync(true);
        serviceRequestService.Setup(s => s.AddNoteAsync(10, UserId, "Кога ще е готов?")).ReturnsAsync(true);

        var result = await controller.AddNote(10, new RequestNoteFormViewModel { Content = "Кога ще е готов?" });

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(ServiceRequestsController.Details), redirect.ActionName);
        serviceRequestService.Verify(s => s.AddNoteAsync(10, UserId, "Кога ще е готов?"), Times.Once);
    }

    [Fact]
    public async Task AddNote_InvalidNote_RedirectsWithErrorMessage()
    {
        var controller = CreateController(isAdministrator: true);
        controller.ModelState.AddModelError("Content", "Твърде кратка.");

        var result = await controller.AddNote(10, new RequestNoteFormViewModel { Content = "a" });

        Assert.IsType<RedirectToActionResult>(result);
        Assert.NotNull(controller.TempData[TempDataKeys.ErrorMessage]);
        serviceRequestService.Verify(s => s.AddNoteAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task AddNote_ForeignRequest_ReturnsNotFound()
    {
        var controller = CreateController();
        SetOwnCustomer(OwnCustomerId);
        serviceRequestService.Setup(s => s.IsOwnedByAsync(10, OwnCustomerId)).ReturnsAsync(false);

        var result = await controller.AddNote(10, new RequestNoteFormViewModel { Content = "Здравейте" });

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Edit_MissingRequest_ReturnsNotFound()
    {
        var controller = CreateController(isAdministrator: true);

        var result = await controller.Edit(999);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task DeleteConfirmed_ExistingRequest_RedirectsToIndex()
    {
        var controller = CreateController(isAdministrator: true);
        serviceRequestService.Setup(s => s.DeleteAsync(10)).ReturnsAsync(true);

        var result = await controller.DeleteConfirmed(10);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(ServiceRequestsController.Index), redirect.ActionName);
        Assert.Equal("Заявката е изтрита.", controller.TempData[TempDataKeys.SuccessMessage]);
    }

    private ServiceRequestsController CreateController(bool isAdministrator = false)
    {
        return new ServiceRequestsController(serviceRequestService.Object, customerService.Object)
            .WithUser(UserId, isAdministrator);
    }

    private void SetOwnCustomer(int? customerId)
    {
        customerService.Setup(s => s.GetIdByUserIdAsync(UserId)).ReturnsAsync(customerId);
    }
}
