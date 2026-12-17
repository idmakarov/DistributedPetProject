namespace Auth.Application.Features.Login;

public sealed record AuthTokensDto(
    string AccessToken,
    string RefreshToken);