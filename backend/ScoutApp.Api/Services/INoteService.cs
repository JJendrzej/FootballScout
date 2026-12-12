using ScoutApp.Api.Dtos;

namespace ScoutApp.Api.Services;

public interface INoteService
{
    ///<summary>Notatki zawodnika, najnowsze pierwsze</summary>
    Task<IReadOnlyList<NoteDto>> GetForPlayerAsync(int playerId, CancellationToken ct = default);
    Task<NoteDto> CreateAsync(int playerId, NoteUpsertDto dto, CancellationToken ct = default);
    Task<NoteDto> UpdateAsync(int id, NoteUpsertDto dto, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}
