namespace Common.Contracts.Auth;

public record RegisterRequestDto(
    string Username,
    string Password,
    string Name);