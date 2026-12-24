namespace Common.Contracts.Auth;

public sealed record RefreshTokenResponseDto(
    string AccessToken,
    string RefreshToken);