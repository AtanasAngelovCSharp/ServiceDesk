using System.ComponentModel.DataAnnotations;

namespace ServiceDesk.Data.Models.Enums;

public enum DeviceType
{
    [Display(Name = "Принтер")]
    Printer,

    [Display(Name = "Многофункционално устройство")]
    MFC,

    [Display(Name = "Лаптоп")]
    Laptop,

    [Display(Name = "Настолен компютър")]
    PC,

    [Display(Name = "Друго")]
    Other
}

