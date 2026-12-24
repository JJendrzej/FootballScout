namespace ScoutApp.Api.Dtos;

public record AuthResponseDto(string Token, DateTime ExpiresAt, UserDto User);
