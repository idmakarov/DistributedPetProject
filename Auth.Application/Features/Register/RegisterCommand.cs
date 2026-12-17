namespace Auth.Application.Features.Register;

public sealed record RegisterCommand(
    string Username,
    string Password,
    string? IpAddress);