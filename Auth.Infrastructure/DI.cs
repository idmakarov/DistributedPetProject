using Auth.Application.Features.Login;
using Auth.Application.Features.Logout;
using Auth.Application.Features.Refresh;
using Auth.Application.Features.Register;
using Auth.Application.Interfaces;
using Auth.Domain.Repositories;
using Auth.Infrastructure.Persistence;
using Auth.Infrastructure.Persistence.Repositories;
using Auth.Infrastructure.Security;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Auth.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        // PostgreSQL + UnitOfWork
        services.AddDbContext<AuthDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("Database")));

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AuthDbContext>());
        services.AddScoped<IUserRepository, UserRepository>();

        // Security
        services.Configure<JwtOptions>(configuration.GetSection("Jwt"));
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<IJwtProvider, JwtProvider>();

        // Handlers
        services.AddScoped<LoginHandler>();
        services.AddScoped<RegisterHandler>();
        services.AddScoped<LogoutHandler>();
        services.AddScoped<RefreshTokenHandler>();

        // MassTransit + RabbitMQ
        services.AddMassTransit(busConfig =>
        {
            busConfig.AddEntityFrameworkOutbox<AuthDbContext>(outbox =>
            {
                // Set DB provider (PostgreSQL) for proper locks when worker reads the queue
                outbox.UsePostgres();
                
                // Enable Bus Outbox: intercept IPublishEndpoint.Publish() calls
                // and save them to DB before SaveChangesAsync() call
                outbox.UseBusOutbox();
            });
            
            busConfig.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(configuration["RabbitMq:Host"], "/", h =>
                {
                    h.Username(configuration["RabbitMq:Username"] ?? "guest");
                    h.Password(configuration["RabbitMq:Password"] ?? "guest");
                });
            });
        });

        return services;
    }
}