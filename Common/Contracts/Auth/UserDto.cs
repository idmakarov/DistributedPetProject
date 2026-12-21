namespace Common.Contracts.Auth;

public record UserDto(
    string Id,
    string Username,
    string? Name,
    string? Role,
    string? Avatar);