using Auth.Application.Interfaces;
using Auth.Domain.Entities;
using Auth.Domain.Repositories;
using Common.Contracts.Audit;
using Common.Contracts.Auth;
using MassTransit;

namespace Auth.Application.Features.Refresh;

public sealed class RefreshTokenHandler(
    IUserRepository userRepository,
    IJwtProvider jwtProvider,
    IUnitOfWork unitOfWork,
    IPublishEndpoint publishEndpoint)
{
    public async Task<RefreshTokenResponseDto> HandleAsync(RefreshTokenRequestDto command,
        string? ipAddress,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(command.RefreshToken))
            throw new DomainException("Refresh token is required.");

        // 1. Find user by refresh token
        var user = await userRepository.GetByRefreshTokenAsync(command.RefreshToken, ct);
        if (user is null)
            throw new UnauthorizedAccessException("Refresh token is invalid.");

        // 2. Generate new tokens pair
        var newAccessToken = jwtProvider.GenerateAccessToken(user);
        var newRefreshTokenValue = jwtProvider.GenerateRefreshToken();
        var newExpiresAtUtc = DateTime.UtcNow.AddDays(7);

        // 3. Execute rotation inside the aggregate
        user.RefreshSession(
            command.RefreshToken,
            newRefreshTokenValue,
            newExpiresAtUtc,
            ipAddress ?? "unknown");

        // 4. Send event to RabbitMQ for audit service
        // First, publish a message to the Outbox
        var auditMessage = new AuditEventMessage(
            EventId: Guid.NewGuid(),
            UserId: user.Id,
            Action: "TokenRefreshed",
            IpAddress: ipAddress,
            OccurredOnUtc: DateTime.UtcNow);

        await publishEndpoint.Publish(auditMessage, ct);

        // 5. Then save changes and outbox to DB
        await unitOfWork.SaveChangesAsync(ct);
        user.ClearDomainEvents();

        return new RefreshTokenResponseDto(newAccessToken, newRefreshTokenValue);
    }
}