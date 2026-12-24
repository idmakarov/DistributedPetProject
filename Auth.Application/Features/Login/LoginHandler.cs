using Auth.Application.Interfaces;
using Auth.Domain.Repositories;
using Common.Contracts.Audit;
using Common.Contracts.Auth;
using MassTransit;

namespace Auth.Application.Features.Login;

public sealed class LoginHandler(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    IJwtProvider jwtProvider,
    IUnitOfWork unitOfWork,
    IPublishEndpoint publishEndpoint) // Standard interface of MassTransit for publishing to RabbitMQ
{
    public async Task<LoginResponseDto> HandleAsync(LoginRequestDto command,
        string? ipAddress,
        CancellationToken ct = default)
    {
        // 1. Search user by normalized username
        var normalizedUsername = command.Username.Trim().ToLowerInvariant();
        var user = await userRepository.GetByUsernameAsync(normalizedUsername, ct);

        if (user is null)
            throw new UnauthorizedAccessException("Incorrect username or password.");

        // 2. Check password
        var isPasswordValid = passwordHasher.Verify(command.Password, user.PasswordHash);
        if (!isPasswordValid)
            throw new UnauthorizedAccessException("Incorrect username or password.");

        // 3. Generate tokens pair
        var accessToken = jwtProvider.GenerateAccessToken(user);
        var refreshTokenValue = jwtProvider.GenerateRefreshToken();
        var refreshTokenExpiresAt = DateTime.UtcNow.AddDays(7);

        // 4. Call aggregate's business method (it creates RefreshToken and domain event)
        user.Login(refreshTokenValue, refreshTokenExpiresAt, ipAddress ?? "unknown");

        // 5. Publish integration event to RabbitMQ for audit service
        // First, publish a message to the Outbox (it will be recorded in the EF Core ChangeTracker)
        var auditMessage = new AuditEventMessage(
            EventId: Guid.NewGuid(),
            UserId: user.Id,
            Action: "UserLoggedIn",
            IpAddress: ipAddress,
            OccurredOnUtc: DateTime.UtcNow);

        await publishEndpoint.Publish(auditMessage, ct);

        // 6. Then, save both the user/token and the Outbox message within a single PostgreSQL transaction.
        await unitOfWork.SaveChangesAsync(ct);
        user.ClearDomainEvents();

        return new LoginResponseDto(accessToken, refreshTokenValue, user.Id);
    }
}