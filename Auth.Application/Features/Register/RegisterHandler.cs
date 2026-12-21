using Auth.Application.Interfaces;
using Auth.Domain.Entities;
using Auth.Domain.Repositories;
using Common.Contracts;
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
    public async Task<RegisterResponseDto> HandleAsync(RegisterCommand command, CancellationToken ct = default)
    {
        var normalizedUsername = command.Username.Trim().ToLowerInvariant();

        // 1. Check username is unique
        var existingUser = await userRepository.GetByUsernameAsync(normalizedUsername, ct);
        if (existingUser is not null)
            throw new DomainException("Username already exists.");

        // 2. Hash password and create User aggregate
        var passwordHash = passwordHasher.Hash(command.Password);
        var user = User.Register(normalizedUsername, passwordHash);

        // 3. Save to PostgreSQL
        await userRepository.AddAsync(user, ct);
        await unitOfWork.SaveChangesAsync(ct);

        // 4. Send event to RabbitMQ for audit service
        var auditMessage = new AuditEventMessage(
            EventId: Guid.NewGuid(),
            UserId: user.Id,
            Action: "UserRegistered",
            IpAddress: command.IpAddress,
            OccurredOnUtc: DateTime.UtcNow);

        await publishEndpoint.Publish(auditMessage, ct);
        user.ClearDomainEvents();

        return new RegisterResponseDto(user.Id, user.CreatedAtUtc);
    }
}