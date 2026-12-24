using System.ComponentModel.DataAnnotations;

namespace ScoutApp.Api.Dtos;

///<summary>nowe hasło ustawiane przez admina</summary>
public class SetPasswordDto
{
    [Required(ErrorMessage = "Hasło jest wymagane.")]
    public string Password { get; set; } = "";
}
