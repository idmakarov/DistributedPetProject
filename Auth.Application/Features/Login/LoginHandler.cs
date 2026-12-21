using Auth.Application.Interfaces;
using Auth.Domain.Repositories;
using Common.Contracts;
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
    public async Task<LoginResponseDto> HandleAsync(LoginCommand command, CancellationToken ct = default)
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
        user.Login(refreshTokenValue, refreshTokenExpiresAt, command.IpAddress ?? "unknown");

        // 5. Save changes to PostgreSQL
        await unitOfWork.SaveChangesAsync(ct);

        // 6. Publish integration event to RabbitMQ for audit service
        var auditMessage = new AuditEventMessage(
            EventId: Guid.NewGuid(),
            UserId: user.Id,
            Action: "UserLoggedIn",
            IpAddress: command.IpAddress,
            OccurredOnUtc: DateTime.UtcNow);

        await publishEndpoint.Publish(auditMessage, ct);
        user.ClearDomainEvents();

        return new LoginResponseDto(accessToken, refreshTokenValue, user.Id);
    }
}