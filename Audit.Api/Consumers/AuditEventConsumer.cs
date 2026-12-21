using Audit.Api.Entities;
using Audit.Api.Persistence;
using Common.Contracts;
using Common.Contracts.Audit;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Audit.Api.Consumers;

public sealed class AuditEventConsumer(
    AuditDbContext dbContext,
    ILogger<AuditEventConsumer> logger) : IConsumer<AuditEventMessage>
{
    public async Task Consume(ConsumeContext<AuditEventMessage> context)
    {
        var msg = context.Message;

        // Idempotency check (if the same message is received second time)
        var exists = await dbContext.AuditLogs.AnyAsync(x => x.Id == msg.EventId, context.CancellationToken);
        if (exists)
            return;

        var log = new AuditLog
        {
            Id = msg.EventId,
            UserId = msg.UserId,
            Action = msg.Action,
            IpAddress = msg.IpAddress,
            OccurredOnUtc = msg.OccurredOnUtc
        };

        await dbContext.AuditLogs.AddAsync(log, context.CancellationToken);
        await dbContext.SaveChangesAsync(context.CancellationToken);

        logger.LogInformation("Written audit event: {Action} for user {UserId}", msg.Action, msg.UserId);
    }
}