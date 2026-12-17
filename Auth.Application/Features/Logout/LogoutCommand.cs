namespace Auth.Application.Features.Logout;

public sealed record LogoutCommand(
    string RefreshToken,
    string? IpAddress);