namespace Auth.Application.Features.Login;

public sealed record LoginCommand(
    string Username,
    string Password,
    string? IpAddress);