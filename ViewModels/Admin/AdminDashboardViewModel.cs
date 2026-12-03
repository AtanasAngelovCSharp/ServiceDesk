namespace ServiceDesk.ViewModels.Admin;

public class AdminDashboardViewModel
{
    public int CustomersCount { get; set; }
    public int DevicesCount { get; set; }
    public int TechniciansCount { get; set; }
    public int OpenRequestsCount { get; set; }
    public int UnassignedRequestsCount { get; set; }

    public IEnumerable<AdminUserViewModel> Users { get; set; } = new List<AdminUserViewModel>();
}

public class AdminUserViewModel
{
    public string Id { get; set; } = null!;
    public string FullName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public bool IsAdministrator { get; set; }
    public bool HasCustomerProfile { get; set; }
}