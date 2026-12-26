using Audit.Api.Consumers;
using Audit.Api.Endpoints;
using Audit.Api.Persistence;
using Common.Extensions;
using MassTransit;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSwaggerWithJwt("Audit Service API");
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddServiceHealthChecks(builder.Configuration);

// Add DB for audit
builder.Services.AddDbContext<AuditDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Database")));

// Configure MassTransit + register Consumer
builder.Services.AddMassTransit(busConfig =>
{
    busConfig.AddConsumer<AuditEventConsumer>();

    busConfig.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host(builder.Configuration["RabbitMq:Host"], "/", h =>
        {
            h.Username(builder.Configuration["RabbitMq:Username"] ?? "guest");
            h.Password(builder.Configuration["RabbitMq:Password"] ?? "guest");
        });

        // Create automatically "audit-event" queue and bind it to Exchange
        cfg.ConfigureEndpoints(context);
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AuditDbContext>();
    await dbContext.Database.MigrateAsync();
}

app.UseSwagger();
app.UseSwaggerUI();

app.UseAuthentication();
app.UseAuthorization();

app.MapServiceHealthChecks();
app.MapAuditEndpoints();

app.Run();