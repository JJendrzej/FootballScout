namespace ScoutApp.Api.Domain.Entities;

///<summary>Raport skauta dla zawodnika dodanego ręcznie</summary>
public class ScoutReport
{
    public int Id { get; set; }
    public int PlayerId { get; set; }
    public Player Player { get; set; } = null!;
    public string? ObservedMatch { get; set; }
    public DateOnly? ObservedOn { get; set; }

    public int? Technique { get; set; }
    public int? Speed { get; set; }
    public int? Physical { get; set; }
    public int? DecisionMaking { get; set; }
    public int? Potential { get; set; }

    public string? Strengths { get; set; }
    public string? Weaknesses { get; set; }
    public string? Summary { get; set; }

    public DateTime UpdatedAt { get; set; }
}
