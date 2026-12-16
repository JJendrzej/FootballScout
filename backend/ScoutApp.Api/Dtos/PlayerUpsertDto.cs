using System.ComponentModel.DataAnnotations;
using ScoutApp.Api.Domain.Enums;

namespace ScoutApp.Api.Dtos;

public class PlayerUpsertDto
{
    [Required(ErrorMessage = "Imię jest wymagane."), StringLength(100)]
    public string FirstName { get; set; } = "";

    [Required(ErrorMessage = "Nazwisko jest wymagane."), StringLength(100)]
    public string LastName { get; set; } = "";

    [Required(ErrorMessage = "Pozycja jest wymagana.")]
    public Position? Position { get; set; }

    [StringLength(40)]
    public string? DetailedPosition { get; set; }

    public PreferredFoot? Foot { get; set; }
    public DateOnly? BirthDate { get; set; }

    [StringLength(80)]
    public string? Nationality { get; set; }

    [Range(140, 220, ErrorMessage = "Wzrost musi być w przedziale 140–220 cm.")]
    public int? HeightCm { get; set; }

    public int? TeamId { get; set; }

    [StringLength(120)]
    public string? ClubName { get; set; }

    [Range(typeof(decimal), "0", "1000000000", ErrorMessage = "Nieprawidłowa wartość rynkowa.")]
    public decimal? MarketValueEur { get; set; }

    [Url(ErrorMessage = "Nieprawidłowy adres URL."), StringLength(500)]
    public string? PhotoUrl { get; set; }
}
