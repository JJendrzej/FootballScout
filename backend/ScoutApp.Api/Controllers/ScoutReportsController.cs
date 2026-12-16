using Microsoft.AspNetCore.Mvc;
using ScoutApp.Api.Dtos;
using ScoutApp.Api.Services;

namespace ScoutApp.Api.Controllers;

[ApiController]
[Route("api/players/{playerId:int}/report")]
public class ScoutReportsController(IScoutReportService reports) : ControllerBase
{
    ///<summary>Zapis raportu skauta</summary>
    [HttpPut]
    public Task<ScoutReportDto> Upsert(int playerId, ScoutReportUpsertDto dto, CancellationToken ct) =>
        reports.UpsertAsync(playerId, dto, ct);
}
