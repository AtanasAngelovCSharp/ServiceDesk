using Microsoft.EntityFrameworkCore;
using ServiceDesk.Data;
using ServiceDesk.Data.Models;
using ServiceDesk.Services.Interfaces;
using ServiceDesk.ViewModels.Customers;

namespace ServiceDesk.Services;

public class CustomerService : ICustomerService
{
    private readonly ApplicationDbContext context;

    public CustomerService(ApplicationDbContext context)
    {
        this.context = context;
    }

    public async Task<IEnumerable<CustomerIndexViewModel>> GetAllAsync()
    {
        return await context.Customers
            .AsNoTracking()
            .OrderBy(c => c.FullName)
            .Select(c => new CustomerIndexViewModel
            {
                Id = c.Id,
                FullName = c.FullName,
                PhoneNumber = c.PhoneNumber,
                Email = c.Email,
                DevicesCount = c.Devices.Count
            })
            .ToListAsync();
    }

    public async Task<CustomerDetailsViewModel?> GetByIdAsync(int id)
    {
        return await context.Customers
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CustomerDetailsViewModel
            {
                Id = c.Id,
                FullName = c.FullName,
                PhoneNumber = c.PhoneNumber,
                Email = c.Email,
                Address = c.Address,
                Devices = c.Devices
                    .OrderBy(d => d.Brand)
                    .ThenBy(d => d.Model)
                    .Select(d => new CustomerDeviceViewModel
                    {
                        Id = d.Id,
                        Type = d.Type,
                        Brand = d.Brand,
                        Model = d.Model,
                        SerialNumber = d.SerialNumber
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync();
    }

    public async Task CreateAsync(CustomerFormViewModel model)
    {
        var customer = new Customer
        {
            FullName = model.FullName,
            PhoneNumber = model.PhoneNumber,
            Email = model.Email,
            Address = model.Address
        };

        await context.Customers.AddAsync(customer);
        await context.SaveChangesAsync();
    }

    public async Task CreateForUserAsync(string userId, string fullName, string phoneNumber, string email)
    {
        var customer = new Customer
        {
            FullName = fullName,
            PhoneNumber = phoneNumber,
            Email = email,
            UserId = userId
        };

        await context.Customers.AddAsync(customer);
        await context.SaveChangesAsync();
    }

    public async Task<CustomerFormViewModel?> GetForEditAsync(int id)
    {
        return await context.Customers
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CustomerFormViewModel
            {
                FullName = c.FullName,
                PhoneNumber = c.PhoneNumber,
                Email = c.Email,
                Address = c.Address
            })
            .FirstOrDefaultAsync();
    }

    public async Task<bool> EditAsync(int id, CustomerFormViewModel model)
    {
        var customer = await context.Customers.FindAsync(id);
        if (customer == null)
        {
            return false;
        }

        customer.FullName = model.FullName;
        customer.PhoneNumber = model.PhoneNumber;
        customer.Email = model.Email;
        customer.Address = model.Address;

        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> HasDevicesAsync(int id)
    {
        return await context.Devices.AnyAsync(d => d.CustomerId == id);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var customer = await context.Customers.FindAsync(id);
        if (customer == null)
        {
            return false;
        }

        // Deleting a customer cascades to devices and requests, so only customers without devices can be removed
        if (await HasDevicesAsync(id))
        {
            return false;
        }

        context.Customers.Remove(customer);
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<int?> GetIdByUserIdAsync(string userId)
    {
        return await context.Customers
            .Where(c => c.UserId == userId)
            .Select(c => (int?)c.Id)
            .FirstOrDefaultAsync();
    }
}