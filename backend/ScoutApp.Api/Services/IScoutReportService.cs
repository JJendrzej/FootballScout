using ScoutApp.Api.Dtos;

namespace ScoutApp.Api.Services;

public interface IScoutReportService
{
    ///<summary>Tworzy albo nadpisuje raport skauta zawodnika dodanego ręcznie</summary>
    Task<ScoutReportDto> UpsertAsync(int playerId, ScoutReportUpsertDto dto, CancellationToken ct = default);
}
