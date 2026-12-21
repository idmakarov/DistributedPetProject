namespace Common.Contracts.Auth;

public record LoginRequestDto(
    string Username,
    string Password);