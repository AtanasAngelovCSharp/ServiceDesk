using ServiceDesk.Data.Models.Enums;

namespace ServiceDesk.ViewModels.ServiceRequests;

// The search form of the requests list together with its results
public class ServiceRequestQueryViewModel
{
    public string? SearchTerm { get; set; }

    public RequestStatus? Status { get; set; }

    public IEnumerable<ServiceRequestIndexViewModel> Requests { get; set; } = new List<ServiceRequestIndexViewModel>();
}
