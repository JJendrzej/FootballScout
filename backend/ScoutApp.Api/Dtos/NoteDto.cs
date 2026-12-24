namespace ScoutApp.Api.Dtos;

public record NoteDto(int Id, int PlayerId, string Content, int? Rating, DateTime CreatedAt, DateTime UpdatedAt, int? AuthorId, string? AuthorName);
