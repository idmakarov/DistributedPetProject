namespace Common.Contracts.Auth;

public record LoginResponseDto(
    string AccessToken,
    string RefreshToken,
    Guid UserId);