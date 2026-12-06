using ServiceDesk.Data;
using ServiceDesk.Data.Models;
using ServiceDesk.Data.Models.Enums;
using ServiceDesk.Services;
using ServiceDesk.Tests.Infrastructure;
using ServiceDesk.ViewModels.ServiceRequests;
using Xunit;

namespace ServiceDesk.Tests.Services;

public class ServiceRequestServiceTests
{
    private readonly ApplicationDbContext context;
    private readonly ServiceRequestService serviceRequestService;

    // Two customers with one device each, the same data for every test
    private readonly Customer ivan;
    private readonly Customer maria;
    private readonly Device ivanLaptop;
    private readonly Device mariaPrinter;

    public ServiceRequestServiceTests()
    {
        context = TestDbContextFactory.Create();
        serviceRequestService = new ServiceRequestService(context);

        ivan = new Customer { FullName = "Иван Иванов", PhoneNumber = "0888000001" };
        maria = new Customer { FullName = "Мария Петрова", PhoneNumber = "0888000002" };
        ivanLaptop = new Device { Type = DeviceType.Laptop, Brand = "Lenovo", Model = "ThinkPad", Customer = ivan };
        mariaPrinter = new Device { Type = DeviceType.Printer, Brand = "HP", Model = "LaserJet", Customer = maria };

        context.AddRange(ivan, maria, ivanLaptop, mariaPrinter);
        context.SaveChanges();
    }

    [Fact]
    public async Task GetAllAsync_AsAdministrator_ReturnsAllRequestsNewestFirst()
    {
        await AddRequestAsync(ivanLaptop.Id, "Стара заявка", daysAgo: 5);
        await AddRequestAsync(mariaPrinter.Id, "Нова заявка", daysAgo: 1);

        var result = await serviceRequestService.GetAllAsync(new ServiceRequestQueryViewModel());

        Assert.Equal(2, result.TotalCount);
        Assert.Equal("Нова заявка", result.Requests.First().Title);
    }

    [Fact]
    public async Task GetAllAsync_AsCustomer_ReturnsOnlyOwnRequests()
    {
        await AddRequestAsync(ivanLaptop.Id, "Заявка на Иван");
        await AddRequestAsync(mariaPrinter.Id, "Заявка на Мария");

        var result = await serviceRequestService.GetAllAsync(new ServiceRequestQueryViewModel(), maria.Id);

        var request = Assert.Single(result.Requests);
        Assert.Equal("Заявка на Мария", request.Title);
    }

    [Theory]
    [InlineData("Прегрява", 1)]
    [InlineData("LaserJet", 1)]
    [InlineData("Иван", 1)]
    [InlineData("няма такова", 0)]
    public async Task GetAllAsync_WithSearchTerm_SearchesTitleDeviceAndCustomer(string searchTerm, int expectedCount)
    {
        await AddRequestAsync(ivanLaptop.Id, "Прегрява");
        await AddRequestAsync(mariaPrinter.Id, "Засяда хартия");

        var query = new ServiceRequestQueryViewModel { SearchTerm = searchTerm };
        var result = await serviceRequestService.GetAllAsync(query);

        Assert.Equal(expectedCount, result.TotalCount);
    }

    [Fact]
    public async Task GetAllAsync_CustomerSearchingForeignName_FindsNothing()
    {
        await AddRequestAsync(ivanLaptop.Id, "Прегрява");

        var query = new ServiceRequestQueryViewModel { SearchTerm = "Иван" };
        var result = await serviceRequestService.GetAllAsync(query, maria.Id);

        Assert.Empty(result.Requests);
    }

    [Fact]
    public async Task GetAllAsync_WithStatus_ReturnsOnlyThatStatus()
    {
        await AddRequestAsync(ivanLaptop.Id, "Нова", status: RequestStatus.New);
        await AddRequestAsync(ivanLaptop.Id, "Готова", status: RequestStatus.Completed);

        var query = new ServiceRequestQueryViewModel { Status = RequestStatus.Completed };
        var result = await serviceRequestService.GetAllAsync(query);

        var request = Assert.Single(result.Requests);
        Assert.Equal("Готова", request.Title);
    }

    [Fact]
    public async Task GetAllAsync_SecondPage_ReturnsTheRemainingRequests()
    {
        for (int i = 1; i <= 7; i++)
        {
            await AddRequestAsync(ivanLaptop.Id, $"Заявка {i}", daysAgo: i);
        }

        var query = new ServiceRequestQueryViewModel { CurrentPage = 2 };
        var result = await serviceRequestService.GetAllAsync(query);

        Assert.Equal(7, result.TotalCount);
        Assert.Equal(2, result.TotalPages);
        Assert.Equal(2, result.Requests.Count());
        Assert.Equal("Заявка 6", result.Requests.First().Title);
    }

    [Theory]
    [InlineData(999, 2)]
    [InlineData(-5, 1)]
    public async Task GetAllAsync_PageOutOfRange_ShowsNearestPage(int requestedPage, int expectedPage)
    {
        for (int i = 1; i <= 7; i++)
        {
            await AddRequestAsync(ivanLaptop.Id, $"Заявка {i}", daysAgo: i);
        }

        var query = new ServiceRequestQueryViewModel { CurrentPage = requestedPage };
        var result = await serviceRequestService.GetAllAsync(query);

        Assert.Equal(expectedPage, result.CurrentPage);
        Assert.NotEmpty(result.Requests);
    }

    [Fact]
    public async Task GetByIdAsync_ExistingId_ReturnsDetailsWithNotes()
    {
        var author = await AddUserAsync("Системен администратор");
        var request = await AddRequestAsync(mariaPrinter.Id, "Засяда хартия");
        await serviceRequestService.AddNoteAsync(request.Id, author.Id, "Поръчана е част.");

        var result = await serviceRequestService.GetByIdAsync(request.Id);

        Assert.NotNull(result);
        Assert.Equal("HP LaserJet", result.Device);
        Assert.Equal("Мария Петрова", result.CustomerName);
        var note = Assert.Single(result.Notes);
        Assert.Equal("Поръчана е част.", note.Content);
        Assert.Equal("Системен администратор", note.AuthorName);
    }

    [Fact]
    public async Task GetByIdAsync_MissingId_ReturnsNull()
    {
        var result = await serviceRequestService.GetByIdAsync(999);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetDevicesAsync_WithCustomer_ReturnsOnlyOwnDevices()
    {
        var result = await serviceRequestService.GetDevicesAsync(maria.Id);

        var device = Assert.Single(result);
        Assert.Equal("HP LaserJet (Мария Петрова)", device.Text);
    }

    [Fact]
    public async Task GetTechniciansAsync_ReturnsTechniciansOrderedByName()
    {
        context.Technicians.AddRange(
            new Technician { FullName = "Петър Петров", PhoneNumber = "0888111111" },
            new Technician { FullName = "Георги Георгиев", PhoneNumber = "0888222222" });
        await context.SaveChangesAsync();

        var result = (await serviceRequestService.GetTechniciansAsync()).ToList();

        Assert.Equal("Георги Георгиев", result[0].Text);
        Assert.Equal("Петър Петров", result[1].Text);
    }

    [Fact]
    public async Task CreateAsync_CompletedRequest_SetsCompletedOn()
    {
        var model = CreateForm(ivanLaptop.Id, RequestStatus.Completed);

        await serviceRequestService.CreateAsync(model);

        var request = Assert.Single(context.ServiceRequests);
        Assert.Equal("Не се включва", request.Title);
        Assert.NotNull(request.CompletedOn);
    }

    [Fact]
    public async Task CreateAsync_NewRequest_LeavesCompletedOnEmpty()
    {
        await serviceRequestService.CreateAsync(CreateForm(ivanLaptop.Id, RequestStatus.New));

        var request = Assert.Single(context.ServiceRequests);
        Assert.Null(request.CompletedOn);
    }

    [Fact]
    public async Task GetForEditAsync_ExistingId_ReturnsFilledForm()
    {
        var request = await AddRequestAsync(ivanLaptop.Id, "Прегрява");

        var result = await serviceRequestService.GetForEditAsync(request.Id);

        Assert.NotNull(result);
        Assert.Equal("Прегрява", result.Title);
        Assert.Equal(ivanLaptop.Id, result.DeviceId);
    }

    [Fact]
    public async Task GetForEditAsync_MissingId_ReturnsNull()
    {
        Assert.Null(await serviceRequestService.GetForEditAsync(999));
    }

    [Fact]
    public async Task EditAsync_ToCompleted_SetsCompletedOn()
    {
        var request = await AddRequestAsync(ivanLaptop.Id, "Прегрява");

        bool success = await serviceRequestService.EditAsync(request.Id, CreateForm(ivanLaptop.Id, RequestStatus.Completed));

        Assert.True(success);
        var edited = await context.ServiceRequests.FindAsync(request.Id);
        Assert.Equal(RequestStatus.Completed, edited!.Status);
        Assert.NotNull(edited.CompletedOn);
    }

    [Fact]
    public async Task EditAsync_BackFromCompleted_ClearsCompletedOn()
    {
        var request = await AddRequestAsync(ivanLaptop.Id, "Прегрява", status: RequestStatus.Completed);
        request.CompletedOn = DateTime.Now;
        await context.SaveChangesAsync();

        await serviceRequestService.EditAsync(request.Id, CreateForm(ivanLaptop.Id, RequestStatus.InProgress));

        var edited = await context.ServiceRequests.FindAsync(request.Id);
        Assert.Null(edited!.CompletedOn);
    }

    [Fact]
    public async Task EditAsync_MissingId_ReturnsFalse()
    {
        Assert.False(await serviceRequestService.EditAsync(999, CreateForm(ivanLaptop.Id, RequestStatus.New)));
    }

    [Fact]
    public async Task DeleteAsync_ExistingId_RemovesRequest()
    {
        var request = await AddRequestAsync(ivanLaptop.Id, "Прегрява");

        bool success = await serviceRequestService.DeleteAsync(request.Id);

        Assert.True(success);
        Assert.Empty(context.ServiceRequests);
    }

    [Fact]
    public async Task DeleteAsync_MissingId_ReturnsFalse()
    {
        Assert.False(await serviceRequestService.DeleteAsync(999));
    }

    [Fact]
    public async Task GetDashboardAsync_CountsRequestsByStatus()
    {
        await AddRequestAsync(ivanLaptop.Id, "1", status: RequestStatus.New);
        await AddRequestAsync(ivanLaptop.Id, "2", status: RequestStatus.New);
        await AddRequestAsync(ivanLaptop.Id, "3", status: RequestStatus.InProgress);
        await AddRequestAsync(ivanLaptop.Id, "4", status: RequestStatus.WaitingForParts);
        await AddRequestAsync(ivanLaptop.Id, "5", status: RequestStatus.Completed);

        var result = await serviceRequestService.GetDashboardAsync();

        Assert.Equal(2, result.NewCount);
        Assert.Equal(1, result.InProgressCount);
        Assert.Equal(1, result.WaitingForPartsCount);
        Assert.Equal(1, result.CompletedCount);
    }

    [Fact]
    public async Task DeviceExistsAsync_WithCustomer_AcceptsOnlyOwnDevice()
    {
        Assert.True(await serviceRequestService.DeviceExistsAsync(mariaPrinter.Id));
        Assert.True(await serviceRequestService.DeviceExistsAsync(mariaPrinter.Id, maria.Id));
        Assert.False(await serviceRequestService.DeviceExistsAsync(ivanLaptop.Id, maria.Id));
        Assert.False(await serviceRequestService.DeviceExistsAsync(999));
    }

    [Fact]
    public async Task TechnicianExistsAsync_ReturnsWhetherTechnicianExists()
    {
        var technician = new Technician { FullName = "Петър Петров", PhoneNumber = "0888111111" };
        context.Technicians.Add(technician);
        await context.SaveChangesAsync();

        Assert.True(await serviceRequestService.TechnicianExistsAsync(technician.Id));
        Assert.False(await serviceRequestService.TechnicianExistsAsync(999));
    }

    [Fact]
    public async Task IsOwnedByAsync_ChecksTheOwnerOfTheDevice()
    {
        var request = await AddRequestAsync(ivanLaptop.Id, "Прегрява");

        Assert.True(await serviceRequestService.IsOwnedByAsync(request.Id, ivan.Id));
        Assert.False(await serviceRequestService.IsOwnedByAsync(request.Id, maria.Id));
    }

    [Fact]
    public async Task AddNoteAsync_ExistingRequest_SavesTrimmedNote()
    {
        var author = await AddUserAsync("Мария Петрова");
        var request = await AddRequestAsync(mariaPrinter.Id, "Засяда хартия");

        bool success = await serviceRequestService.AddNoteAsync(request.Id, author.Id, "  Кога ще е готов?  ");

        Assert.True(success);
        var note = Assert.Single(context.RequestNotes);
        Assert.Equal("Кога ще е готов?", note.Content);
        Assert.Equal(author.Id, note.AuthorId);
    }

    [Fact]
    public async Task AddNoteAsync_MissingRequest_ReturnsFalse()
    {
        var author = await AddUserAsync("Мария Петрова");

        bool success = await serviceRequestService.AddNoteAsync(999, author.Id, "Кога ще е готов?");

        Assert.False(success);
        Assert.Empty(context.RequestNotes);
    }

    private async Task<ServiceRequest> AddRequestAsync(
        int deviceId, string title, RequestStatus status = RequestStatus.New, int daysAgo = 0)
    {
        var request = new ServiceRequest
        {
            Title = title,
            ProblemDescription = "Описание на проблема.",
            Status = status,
            CreatedOn = DateTime.Now.AddDays(-daysAgo),
            DeviceId = deviceId
        };
        context.ServiceRequests.Add(request);
        await context.SaveChangesAsync();
        return request;
    }

    private async Task<ApplicationUser> AddUserAsync(string fullName)
    {
        var user = new ApplicationUser { UserName = Guid.NewGuid() + "@test.bg", FullName = fullName };
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user;
    }

    private static ServiceRequestFormViewModel CreateForm(int deviceId, RequestStatus status)
    {
        return new ServiceRequestFormViewModel
        {
            Title = "Не се включва",
            ProblemDescription = "Устройството не се включва изобщо.",
            Status = status,
            EstimatedPrice = 50,
            DeviceId = deviceId
        };
    }
}
