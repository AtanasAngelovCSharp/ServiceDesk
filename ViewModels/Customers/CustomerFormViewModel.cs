using System.ComponentModel.DataAnnotations;
using static ServiceDesk.Common.ValidationConstants;

namespace ServiceDesk.ViewModels.Customers;

public class CustomerFormViewModel
{
    [Required(ErrorMessage = "Името е задължително.")]
    [StringLength(CustomerFullNameMaxLength, MinimumLength = CustomerFullNameMinLength,
        ErrorMessage = "Името трябва да е между {2} и {1} символа.")]
    public string FullName { get; set; } = null!;

    [Required(ErrorMessage = "Телефонът е задължителен.")]
    [StringLength(PhoneNumberMaxLength, MinimumLength = PhoneNumberMinLength,
        ErrorMessage = "Телефонът трябва да е между {2} и {1} символа.")]
    [Phone(ErrorMessage = "Невалиден телефонен номер.")]
    public string PhoneNumber { get; set; } = null!;

    [StringLength(EmailMaxLength, ErrorMessage = "Имейлът може да е до {1} символа.")]
    [EmailAddress(ErrorMessage = "Невалиден имейл адрес.")]
    public string? Email { get; set; }

    [StringLength(AddressMaxLength, ErrorMessage = "Адресът може да е до {1} символа.")]
    public string? Address { get; set; }
}