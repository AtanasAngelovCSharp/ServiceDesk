namespace ServiceDesk.ViewModels.Customers;

public class CustomerIndexViewModel
{
    public int Id { get; set; }
    public string FullName { get; set; } = null!;
    public string PhoneNumber { get; set; } = null!;
    public string? Email { get; set; }
    public int DevicesCount { get; set; }
}