using ServiceDesk.Data.Models.Enums;

namespace ServiceDesk.ViewModels.Devices;

public class DeviceIndexViewModel
{
    public int Id { get; set; }
    public DeviceType Type { get; set; }
    public string Brand { get; set; } = null!;
    public string Model { get; set; } = null!;
    public string? SerialNumber { get; set; }
    public string CustomerName { get; set; } = null!;
    public int RequestsCount { get; set; }
}