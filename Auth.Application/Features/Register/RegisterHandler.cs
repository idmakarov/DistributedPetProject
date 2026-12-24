using Auth.Application.Interfaces;
using Auth.Domain.Entities;
using Auth.Domain.Repositories;
using Common.Contracts.Audit;
using Common.Contracts.Auth;
using MassTransit;

namespace Auth.Application.Features.Register;

public sealed class RegisterHandler(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    IUnitOfWork unitOfWork,
    IPublishEndpoint publishEndpoint)
{
    public async Task<RegisterResponseDto> HandleAsync(RegisterRequestDto command,
        string? ipAddress,
        CancellationToken ct = default)
    {
        var normalizedUsername = command.Username.Trim().ToLowerInvariant();

        // 1. Check username is unique
        var existingUser = await userRepository.GetByUsernameAsync(normalizedUsername, ct);
        if (existingUser is not null)
            throw new DomainException("Username already exists.");

        // 2. Hash password and create User aggregate
        var passwordHash = passwordHasher.Hash(command.Password);
        var user = User.Register(normalizedUsername, passwordHash);
        
        // 3. Add the new User to EF Core's ChangeTracker
        await userRepository.AddAsync(user, ct);

        // 4. Send event to RabbitMQ for audit service
        // First, publish a message to the Outbox
        var auditMessage = new AuditEventMessage(
            EventId: Guid.NewGuid(),
            UserId: user.Id,
            Action: "UserRegistered",
            IpAddress: ipAddress,
            OccurredOnUtc: DateTime.UtcNow);

        await publishEndpoint.Publish(auditMessage, ct);

        // 5. Then save changes and outbox to PostgreSQL
        await unitOfWork.SaveChangesAsync(ct);
        user.ClearDomainEvents();

        return new RegisterResponseDto(user.Id, user.CreatedAtUtc);
    }
}