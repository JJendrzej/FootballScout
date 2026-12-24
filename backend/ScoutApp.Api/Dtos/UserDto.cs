namespace ScoutApp.Api.Dtos;

public record UserDto(int Id, string UserName, string DisplayName, IReadOnlyList<string> Roles, DateTime CreatedAt, bool IsBlocked);
