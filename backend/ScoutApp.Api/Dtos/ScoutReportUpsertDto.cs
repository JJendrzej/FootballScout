using System.ComponentModel.DataAnnotations;

namespace ScoutApp.Api.Dtos;

public class ScoutReportUpsertDto
{
    private const string RatingError = "Ocena musi być w skali 1–5.";

    [StringLength(200, ErrorMessage = "Maksymalnie 200 znaków.")]
    public string? ObservedMatch { get; set; }

    public DateOnly? ObservedOn { get; set; }

    [Range(1, 5, ErrorMessage = RatingError)]
    public int? Technique { get; set; }

    [Range(1, 5, ErrorMessage = RatingError)]
    public int? Speed { get; set; }

    [Range(1, 5, ErrorMessage = RatingError)]
    public int? Physical { get; set; }

    [Range(1, 5, ErrorMessage = RatingError)]
    public int? DecisionMaking { get; set; }

    [Range(1, 5, ErrorMessage = RatingError)]
    public int? Potential { get; set; }

    [StringLength(2000, ErrorMessage = "Maksymalnie 2000 znaków.")]
    public string? Strengths { get; set; }

    [StringLength(2000, ErrorMessage = "Maksymalnie 2000 znaków.")]
    public string? Weaknesses { get; set; }

    [StringLength(2000, ErrorMessage = "Maksymalnie 2000 znaków.")]
    public string? Summary { get; set; }
}