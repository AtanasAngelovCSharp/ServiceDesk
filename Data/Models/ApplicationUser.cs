using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using static ServiceDesk.Common.ValidationConstants;

namespace ServiceDesk.Data.Models;

public class ApplicationUser : IdentityUser
{
    [Required]
    [MaxLength(UserFullNameMaxLength)]
    public string FullName { get; set; } = null!;
}
