using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using static ServiceDesk.Common.ValidationConstants;

namespace ServiceDesk.Data.Models;

// A comment on a service request, written by the customer or by the staff
public class RequestNote
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(NoteContentMaxLength)]
    public string Content { get; set; } = null!;

    [Required]
    public DateTime CreatedOn { get; set; }

    [Required]
    public int ServiceRequestId { get; set; }

    [ForeignKey(nameof(ServiceRequestId))]
    public ServiceRequest ServiceRequest { get; set; } = null!;

    [Required]
    public string AuthorId { get; set; } = null!;

    [ForeignKey(nameof(AuthorId))]
    public ApplicationUser Author { get; set; } = null!;
}
