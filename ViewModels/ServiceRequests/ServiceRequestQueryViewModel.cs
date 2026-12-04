using ServiceDesk.Data.Models.Enums;

namespace ServiceDesk.ViewModels.ServiceRequests;

// The search form of the requests list together with its results
public class ServiceRequestQueryViewModel
{
    public const int RequestsPerPage = 5;

    public string? SearchTerm { get; set; }

    public RequestStatus? Status { get; set; }

    public int CurrentPage { get; set; } = 1;

    public int TotalCount { get; set; }

    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)RequestsPerPage);

    public IEnumerable<ServiceRequestIndexViewModel> Requests { get; set; } = new List<ServiceRequestIndexViewModel>();
}
