using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ServiceDesk.Data;
using ServiceDesk.Data.Models;
using ServiceDesk.Services.Interfaces;
using ServiceDesk.ViewModels.Devices;
using ServiceDesk.ViewModels.ServiceRequests;

namespace ServiceDesk.Services;

public class DeviceService : IDeviceService
{
    private readonly ApplicationDbContext context;

    public DeviceService(ApplicationDbContext context)
    {
        this.context = context;
    }

    public async Task<IEnumerable<DeviceIndexViewModel>> GetAllAsync(int? customerId = null)
    {
        var devices = context.Devices.AsNoTracking();

        // A customer sees only their own devices, an administrator passes null and sees all
        if (customerId != null)
        {
            devices = devices.Where(d => d.CustomerId == customerId);
        }

        return await devices
            .OrderBy(d => d.Brand)
            .ThenBy(d => d.Model)
            .Select(d => new DeviceIndexViewModel
            {
                Id = d.Id,
                Type = d.Type,
                Brand = d.Brand,
                Model = d.Model,
                SerialNumber = d.SerialNumber,
                CustomerName = d.Customer.FullName,
                RequestsCount = d.ServiceRequests.Count
            })
            .ToListAsync();
    }

    public async Task<DeviceDetailsViewModel?> GetByIdAsync(int id)
    {
        return await context.Devices
            .AsNoTracking()
            .Where(d => d.Id == id)
            .Select(d => new DeviceDetailsViewModel
            {
                Id = d.Id,
                Type = d.Type,
                Brand = d.Brand,
                Model = d.Model,
                SerialNumber = d.SerialNumber,
                CustomerId = d.CustomerId,
                CustomerName = d.Customer.FullName,
                Requests = d.ServiceRequests
                    .OrderByDescending(sr => sr.CreatedOn)
                    .Select(sr => new ServiceRequestIndexViewModel
                    {
                        Id = sr.Id,
                        Title = sr.Title,
                        Status = sr.Status.ToString(),
                        CreatedOn = sr.CreatedOn.ToString("dd.MM.yyyy"),
                        Device = d.Brand + " " + d.Model,
                        TechnicianName = sr.Technician != null ? sr.Technician.FullName : null
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync();
    }

    public async Task CreateAsync(DeviceFormViewModel model)
    {
        var device = new Device
        {
            Type = model.Type,
            Brand = model.Brand,
            Model = model.Model,
            SerialNumber = model.SerialNumber,
            CustomerId = model.CustomerId
        };

        await context.Devices.AddAsync(device);
        await context.SaveChangesAsync();
    }

    public async Task<DeviceFormViewModel?> GetForEditAsync(int id)
    {
        return await context.Devices
            .AsNoTracking()
            .Where(d => d.Id == id)
            .Select(d => new DeviceFormViewModel
            {
                Type = d.Type,
                Brand = d.Brand,
                Model = d.Model,
                SerialNumber = d.SerialNumber,
                CustomerId = d.CustomerId
            })
            .FirstOrDefaultAsync();
    }

    public async Task<bool> EditAsync(int id, DeviceFormViewModel model)
    {
        var device = await context.Devices.FindAsync(id);
        if (device == null)
        {
            return false;
        }

        device.Type = model.Type;
        device.Brand = model.Brand;
        device.Model = model.Model;
        device.SerialNumber = model.SerialNumber;
        device.CustomerId = model.CustomerId;

        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> HasRequestsAsync(int id)
    {
        return await context.ServiceRequests.AnyAsync(sr => sr.DeviceId == id);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var device = await context.Devices.FindAsync(id);
        if (device == null)
        {
            return false;
        }

        // Deleting a device cascades to its service requests, so only devices without requests can be removed
        if (await HasRequestsAsync(id))
        {
            return false;
        }

        context.Devices.Remove(device);
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<IEnumerable<SelectListItem>> GetCustomersAsync()
    {
        return await context.Customers
            .AsNoTracking()
            .OrderBy(c => c.FullName)
            .Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.FullName + " (" + c.PhoneNumber + ")"
            })
            .ToListAsync();
    }

    public async Task<bool> CustomerExistsAsync(int id)
    {
        return await context.Customers.AnyAsync(c => c.Id == id);
    }

    public async Task<bool> IsOwnedByAsync(int deviceId, int customerId)
    {
        return await context.Devices.AnyAsync(d => d.Id == deviceId && d.CustomerId == customerId);
    }
}