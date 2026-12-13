using Microsoft.AspNetCore.Mvc;
using ScoutApp.Api.Dtos;
using ScoutApp.Api.Services;

namespace ScoutApp.Api.Controllers;

[ApiController]
[Route("api")]
public class MetaController(ITeamService teams, IMetaService meta) : ControllerBase
{
    [HttpGet("teams")]
    public Task<IReadOnlyList<TeamDto>> Teams(CancellationToken ct) => teams.GetAllAsync(ct);

    ///<summary>Słowniki dla frontendu: pozycje, katalog metryk, ustawienia sezonu</summary>
    [HttpGet("meta")]
    public MetaDto Meta() => meta.GetMeta();
}
