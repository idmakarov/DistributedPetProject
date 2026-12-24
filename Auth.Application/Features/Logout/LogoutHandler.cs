using Auth.Application.Interfaces;
using Auth.Domain.Entities;
using Auth.Domain.Repositories;
using Common.Contracts.Audit;
using Common.Contracts.Auth;
using MassTransit;

namespace Auth.Application.Features.Logout;

public sealed class LogoutHandler(
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    IPublishEndpoint publishEndpoint)
{
    public async Task<LogoutResponseDto> HandleAsync(LogoutRequestDto command,
        string? ipAddress,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(command.RefreshToken))
            throw new DomainException("Refresh token is required.");

        // 1. Find user by its active refresh token
        var user = await userRepository.GetByRefreshTokenAsync(command.RefreshToken, ct);
        if (user is null)
            throw new DomainException("Session not found.");

        // 2. Call token revoke inside aggregate
        user.Logout(command.RefreshToken);

        // 3. Send event RabbitMQ for audit service
        // First, publish a message to the Outbox
        var auditMessage = new AuditEventMessage(
            EventId: Guid.NewGuid(),
            UserId: user.Id,
            Action: "UserLoggedOut",
            IpAddress: ipAddress,
            OccurredOnUtc: DateTime.UtcNow);

        await publishEndpoint.Publish(auditMessage, ct);

        // 4. Then save changes and outbox to PostgreSQL
        await unitOfWork.SaveChangesAsync(ct);
        user.ClearDomainEvents();

        return new LogoutResponseDto(true);
    }
}