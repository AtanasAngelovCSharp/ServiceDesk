using ServiceDesk.Data.Models.Enums;
using ServiceDesk.ViewModels.ServiceRequests;

namespace ServiceDesk.ViewModels.Devices;

public class DeviceDetailsViewModel
{
    public int Id { get; set; }
    public DeviceType Type { get; set; }
    public string Brand { get; set; } = null!;
    public string Model { get; set; } = null!;
    public string? SerialNumber { get; set; }
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = null!;

    public IEnumerable<ServiceRequestIndexViewModel> Requests { get; set; }
        = new List<ServiceRequestIndexViewModel>();
}