namespace ScoutApp.Api.Services;

///<summary>gotowy plik PDF i proponowana nazwa pliku</summary>
public sealed record PlayerReportFile(byte[] Content, string FileName);

public interface IPlayerReportService
{
    Task<PlayerReportFile> GeneratePdfAsync(int playerId, CancellationToken ct = default);
}