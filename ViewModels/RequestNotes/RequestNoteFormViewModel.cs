using System.ComponentModel.DataAnnotations;
using static ServiceDesk.Common.ValidationConstants;

namespace ServiceDesk.ViewModels.RequestNotes;

public class RequestNoteFormViewModel
{
    [Required(ErrorMessage = "Бележката не може да е празна.")]
    [StringLength(NoteContentMaxLength, MinimumLength = NoteContentMinLength,
    ErrorMessage = "Бележката трябва да е между {2} и {1} символа.")]
    public string Content { get; set; } = null!;
}
