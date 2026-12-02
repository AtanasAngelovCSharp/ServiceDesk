using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using ServiceDesk.Data.Models.Enums;
using static ServiceDesk.Common.ValidationConstants;

namespace ServiceDesk.ViewModels.Devices;

public class DeviceFormViewModel
{
    [Required(ErrorMessage = "Типът е задължителен.")]
    [EnumDataType(typeof(DeviceType), ErrorMessage = "Невалиден тип устройство.")]
    public DeviceType Type { get; set; }

    [Required(ErrorMessage = "Марката е задължителна.")]
    [StringLength(DeviceBrandMaxLength, ErrorMessage = "Марката може да е до {1} символа.")]
    public string Brand { get; set; } = null!;

    [Required(ErrorMessage = "Моделът е задължителен.")]
    [StringLength(DeviceModelMaxLength, ErrorMessage = "Моделът може да е до {1} символа.")]
    public string Model { get; set; } = null!;

    [StringLength(SerialNumberMaxLength, ErrorMessage = "Серийният номер може да е до {1} символа.")]
    public string? SerialNumber { get; set; }

    [Required(ErrorMessage = "Изберете клиент.")]
    [Range(1, int.MaxValue, ErrorMessage = "Изберете клиент.")]
    public int CustomerId { get; set; }

    public IEnumerable<SelectListItem> Customers { get; set; } = new List<SelectListItem>();
}