using System.ComponentModel.DataAnnotations;

namespace ScoutApp.Api.Dtos;

public class LoginDto
{
    [Required(ErrorMessage = "Login jest wymagany.")]
    public string UserName { get; set; } = "";

    [Required(ErrorMessage = "Hasło jest wymagane.")]
    public string Password { get; set; } = "";
}
