using Microsoft.EntityFrameworkCore;
using ScoutApp.Api.Data;
using ScoutApp.Api.Domain.Entities;
using ScoutApp.Api.Domain.Enums;
using ScoutApp.Api.Dtos;
using ScoutApp.Api.Errors;
using ScoutApp.Api.Auth;

namespace ScoutApp.Api.Services;

public class ScoutReportService(AppDbContext db, ICurrentUser currentUser) : IScoutReportService
{
    public async Task<ScoutReportDto> UpsertAsync(int playerId, ScoutReportUpsertDto dto, CancellationToken ct = default)
    {
        var player = await db.Players
                         .Include(p => p.ScoutReport)
                         .FirstOrDefaultAsync(p => p.Id == playerId, ct)
                     ?? throw new NotFoundException("Zawodnik", playerId);

        if (player.Source == DataSource.Import)
            throw new ConflictException(
                "Raport tylko dla zawodników dodanych ręcznie",
                "Zawodnicy z bazy StatsBomb są oceniani na podstawie statystyk; raport skauta mają tylko zawodnicy dodani ręcznie.");

        if (!currentUser.CanModify(player.CreatedByUserId))
            throw new ForbiddenException("Brak uprawnień",
                "Raport może uzupełnić tylko skaut, który dodał zawodnika, albo administrator.");

        if (dto.ObservedOn > DateOnly.FromDateTime(DateTime.UtcNow))
            throw new FieldValidationException(nameof(dto.ObservedOn), "Data obserwacji nie może być z przyszłości.");

        var report = player.ScoutReport;
        if (report is null)
        {
            report = new ScoutReport { PlayerId = playerId };
            db.ScoutReports.Add(report);
        }

        report.ObservedMatch = NullIfEmpty(dto.ObservedMatch);
        report.ObservedOn = dto.ObservedOn;
        report.Technique = dto.Technique;
        report.Speed = dto.Speed;
        report.Physical = dto.Physical;
        report.DecisionMaking = dto.DecisionMaking;
        report.Potential = dto.Potential;
        report.Strengths = NullIfEmpty(dto.Strengths);
        report.Weaknesses = NullIfEmpty(dto.Weaknesses);
        report.Summary = NullIfEmpty(dto.Summary);
        report.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return ToDto(report);
    }

    public static ScoutReportDto ToDto(ScoutReport r) => new(
        r.ObservedMatch, r.ObservedOn,
        r.Technique, r.Speed, r.Physical, r.DecisionMaking, r.Potential,
        r.Strengths, r.Weaknesses, r.Summary, r.UpdatedAt);

    private static string? NullIfEmpty(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
