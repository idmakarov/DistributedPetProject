namespace Common.Dto;

public record UserDto(
    string Id,
    string Login,
    string Name,
    string Role,
    string? Avatar);