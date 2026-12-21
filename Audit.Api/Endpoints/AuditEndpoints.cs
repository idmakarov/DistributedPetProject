using Audit.Api.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Audit.Api.Endpoints;

public static class AuditEndpoints
{
    public static void MapAuditEndpoints(this IEndpointRouteBuilder app)
    {
        // Retrieve last 50 records for selected userId
        app.MapGet("/api/audit/users/{userId:guid}", async (
            Guid userId,
            AuditDbContext dbContext,
            CancellationToken ct) =>
        {
            var logs = await dbContext.AuditLogs
                .AsNoTracking()
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.OccurredOnUtc)
                .Take(50)
                .ToListAsync(ct);

            return Results.Ok(logs);
        });
    }
}