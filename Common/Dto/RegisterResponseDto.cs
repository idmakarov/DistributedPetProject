namespace Common.Dto;

public record RegisterResponseDto(
    string Id,
    string Login,
    string Name,
    string Role,
    string Status,
    DateTime CreatedAt);