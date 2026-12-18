using ScoutApp.Api.Dtos;

namespace ScoutApp.Api.Reports;

///<summary>dane do raportu PDF – te same DTO co w profilu, zbiera je PlayerReportService</summary>
public sealed record PlayerReportModel(
    PlayerDetailDto Player,
    IReadOnlyList<NoteDto> Notes,
    IReadOnlyList<PlayerMatchDto> RecentMatches,
    bool ShowPersonalData,
    DateOnly GeneratedOn);
