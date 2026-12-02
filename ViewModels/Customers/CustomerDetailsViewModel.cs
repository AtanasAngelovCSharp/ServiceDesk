using ServiceDesk.Data.Models.Enums;

namespace ServiceDesk.ViewModels.Customers;

public class CustomerDetailsViewModel
{
    public int Id { get; set; }
    public string FullName { get; set; } = null!;
    public string PhoneNumber { get; set; } = null!;
    public string? Email { get; set; }
    public string? Address { get; set; }

    public IEnumerable<CustomerDeviceViewModel> Devices { get; set; }
        = new List<CustomerDeviceViewModel>();
}

public class CustomerDeviceViewModel
{
    public int Id { get; set; }
    public DeviceType Type { get; set; }
    public string Brand { get; set; } = null!;
    public string Model { get; set; } = null!;
    public string? SerialNumber { get; set; }
}