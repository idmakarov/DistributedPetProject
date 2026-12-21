namespace Auth.Application.Features.Refresh;

public sealed record RefreshTokenCommand(
    string RefreshToken,
    string? IpAddress);