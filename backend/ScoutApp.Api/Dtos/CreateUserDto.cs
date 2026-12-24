using System.ComponentModel.DataAnnotations;

namespace ScoutApp.Api.Dtos;

public class CreateUserDto
{
    [Required(ErrorMessage = "Nazwa jest wymagana."), StringLength(100, ErrorMessage = "Nazwa może mieć najwyżej 100 znaków.")]
    public string DisplayName { get; set; } = "";

    [Required(ErrorMessage = "Login jest wymagany.")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Login musi mieć od 3 do 50 znaków.")]
    public string UserName { get; set; } = "";

    //wymagania hasła sprawdzane w Program.cs
    [Required(ErrorMessage = "Hasło jest wymagane.")]
    public string Password { get; set; } = "";
}
