using Microsoft.AspNetCore.Mvc;
using ScoutApp.Api.Services;

namespace ScoutApp.Api.Controllers;

[ApiController]
[Route("api/players/{playerId:int}/pdf")]
public class PlayerPdfController(IPlayerReportService reports) : ControllerBase
{
    ///<summary>raport PDF zawodnika do pobrania</summary>
    [HttpGet]
    [Produces("application/pdf")]
    public async Task<IActionResult> Get(int playerId, CancellationToken ct)
    {
        var file = await reports.GeneratePdfAsync(playerId, ct);
        return File(file.Content, "application/pdf", file.FileName);
    }
}
