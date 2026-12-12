using System.ComponentModel.DataAnnotations;

namespace ScoutApp.Api.Dtos;

public class NoteUpsertDto
{
    [Required(ErrorMessage = "Treść notatki jest wymagana."), StringLength(4000, MinimumLength = 1)]
    public string Content { get; set; } = "";

    [Range(1, 10, ErrorMessage = "Ocena musi być w skali 1–10.")]
    public int? Rating { get; set; }
}
