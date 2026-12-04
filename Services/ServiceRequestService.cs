using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ServiceDesk.Data;
using ServiceDesk.Data.Models;
using ServiceDesk.Data.Models.Enums;
using ServiceDesk.Services.Interfaces;
using ServiceDesk.ViewModels.Home;
using ServiceDesk.ViewModels.RequestNotes;
using ServiceDesk.ViewModels.ServiceRequests;

namespace ServiceDesk.Services;

public class ServiceRequestService : IServiceRequestService
{
    private readonly ApplicationDbContext context;

    public ServiceRequestService(ApplicationDbContext context)
    {
        this.context = context;
    }

    public async Task<ServiceRequestQueryViewModel> GetAllAsync(ServiceRequestQueryViewModel query, int? customerId = null)
    {
        var requests = context.ServiceRequests.AsNoTracking();

        // A customer sees only the requests for their own devices, an administrator passes null and sees all
        if (customerId != null)
        {
            requests = requests.Where(sr => sr.Device.CustomerId == customerId);
        }

        // EF turns Contains into a parameterized LIKE, so the text cannot change the SQL
        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            string term = query.SearchTerm.Trim();
            requests = requests.Where(sr => sr.Title.Contains(term)
                || sr.Device.Brand.Contains(term)
                || sr.Device.Model.Contains(term)
                || sr.Device.Customer.FullName.Contains(term));
        }

        if (query.Status != null)
        {
            requests = requests.Where(sr => sr.Status == query.Status);
        }

        query.TotalCount = await requests.CountAsync();

        // A page number from the address outside the range shows the first or the last page
        query.CurrentPage = Math.Clamp(query.CurrentPage, 1, Math.Max(query.TotalPages, 1));

        query.Requests = await requests
            .OrderByDescending(sr => sr.CreatedOn)
            .ThenByDescending(sr => sr.Id)
            .Skip((query.CurrentPage - 1) * ServiceRequestQueryViewModel.RequestsPerPage)
            .Take(ServiceRequestQueryViewModel.RequestsPerPage)
            .Select(sr => new ServiceRequestIndexViewModel
            {
                Id = sr.Id,
                Title = sr.Title,
                Status = sr.Status.ToString(),
                CreatedOn = sr.CreatedOn.ToString("dd.MM.yyyy"),
                Device = sr.Device.Brand + " " + sr.Device.Model,
                TechnicianName = sr.Technician == null ? null : sr.Technician.FullName
            })
            .ToListAsync();

        return query;
    }

    public async Task<ServiceRequestDetailsViewModel?> GetByIdAsync(int id)
    {
        return await context.ServiceRequests
            .AsNoTracking()
            .Where(sr => sr.Id == id)
            .Select(sr => new ServiceRequestDetailsViewModel
            {
                Id = sr.Id,
                Title = sr.Title,
                Status = sr.Status.ToString(),
                ProblemDescription = sr.ProblemDescription,
                CreatedOn = sr.CreatedOn.ToString("dd.MM.yyyy"),
                CompletedOn = sr.CompletedOn == null ? null : sr.CompletedOn.Value.ToString("dd.MM.yyyy HH:mm"),
                EstimatedPrice = sr.EstimatedPrice,
                Device = sr.Device.Brand + " " + sr.Device.Model,
                CustomerName = sr.Device.Customer.FullName,
                TechnicianName = sr.Technician == null ? null : sr.Technician.FullName,
                Notes = sr.Notes
                    .OrderBy(n => n.CreatedOn)
                    .Select(n => new RequestNoteViewModel
                    {
                        Content = n.Content,
                        CreatedOn = n.CreatedOn.ToString("dd.MM.yyyy HH:mm"),
                        AuthorName = n.Author.FullName
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync();
    }

    public async Task<IEnumerable<SelectListItem>> GetTechniciansAsync()
    {
        return await context.Technicians
            .AsNoTracking()
            .OrderBy(t => t.FullName)
            .Select(t => new SelectListItem
            {
                Value = t.Id.ToString(),
                Text = t.FullName
            })
            .ToListAsync();
    }

    public async Task<IEnumerable<SelectListItem>> GetDevicesAsync(int? customerId = null)
    {
        var devices = context.Devices.AsNoTracking();

        if (customerId != null)
        {
            devices = devices.Where(d => d.CustomerId == customerId);
        }

        return await devices
            .OrderBy(d => d.Brand)
            .Select(d => new SelectListItem
            {
                Value = d.Id.ToString(),
                Text = d.Brand + " " + d.Model + " (" + d.Customer.FullName + ")"
            })
            .ToListAsync();
    }

    public async Task CreateAsync(ServiceRequestFormViewModel model)
    {
        var request = new ServiceRequest
        {
            Title = model.Title,
            ProblemDescription = model.ProblemDescription,
            CreatedOn = DateTime.Now,
            Status = model.Status,
            EstimatedPrice = model.EstimatedPrice,
            DeviceId = model.DeviceId,
            TechnicianId = model.TechnicianId,
            CompletedOn = model.Status == RequestStatus.Completed ? DateTime.Now : null
        };

        await context.ServiceRequests.AddAsync(request);
        await context.SaveChangesAsync();
    }

    public async Task<ServiceRequestFormViewModel?> GetForEditAsync(int id)
    {
        return await context.ServiceRequests
            .AsNoTracking()
            .Where(sr => sr.Id == id)
            .Select(sr => new ServiceRequestFormViewModel
            {
                Title = sr.Title,
                Status = sr.Status,
                ProblemDescription = sr.ProblemDescription,
                EstimatedPrice = sr.EstimatedPrice,
                DeviceId = sr.DeviceId,
                TechnicianId = sr.TechnicianId
            })
            .FirstOrDefaultAsync();
    }

    public async Task<bool> EditAsync(int id, ServiceRequestFormViewModel model)
    {
        var request = await context.ServiceRequests.FindAsync(id);
        if (request == null)
        {
            return false;
        }

        request.Title = model.Title;
        request.ProblemDescription = model.ProblemDescription;
        request.Status = model.Status;
        request.EstimatedPrice = model.EstimatedPrice;
        request.DeviceId = model.DeviceId;
        request.TechnicianId = model.TechnicianId;

        if (request.Status == RequestStatus.Completed && request.CompletedOn == null)
        {
            request.CompletedOn = DateTime.Now;
        }
        else if (request.Status != RequestStatus.Completed)
        {
            request.CompletedOn = null;
        }

        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var request = await context.ServiceRequests.FindAsync(id);
        if (request == null)
        {
            return false;
        }

        context.ServiceRequests.Remove(request);
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<HomeIndexViewModel> GetDashboardAsync()
    {
        return new HomeIndexViewModel
        {
            NewCount = await context.ServiceRequests.CountAsync(sr => sr.Status == RequestStatus.New),
            InProgressCount = await context.ServiceRequests.CountAsync(sr => sr.Status == RequestStatus.InProgress),
            WaitingForPartsCount = await context.ServiceRequests.CountAsync(sr => sr.Status == RequestStatus.WaitingForParts),
            CompletedCount = await context.ServiceRequests.CountAsync(sr => sr.Status == RequestStatus.Completed)
        };
    }

    // With a customer id the device must also belong to that customer
    public async Task<bool> DeviceExistsAsync(int id, int? customerId = null)
    {
        return await context.Devices
            .AnyAsync(d => d.Id == id && (customerId == null || d.CustomerId == customerId));
    }

    public async Task<bool> TechnicianExistsAsync(int id)
    {
        return await context.Technicians.AnyAsync(t => t.Id == id);
    }

    public async Task<bool> IsOwnedByAsync(int requestId, int customerId)
    {
        return await context.ServiceRequests
            .AnyAsync(sr => sr.Id == requestId && sr.Device.CustomerId == customerId);
    }

    public async Task<bool> AddNoteAsync(int requestId, string authorId, string content)
    {
        if (!await context.ServiceRequests.AnyAsync(sr => sr.Id == requestId))
        {
            return false;
        }

        var note = new RequestNote
        {
            Content = content.Trim(),
            CreatedOn = DateTime.Now,
            ServiceRequestId = requestId,
            AuthorId = authorId
        };

        await context.RequestNotes.AddAsync(note);
        await context.SaveChangesAsync();
        return true;
    }
}