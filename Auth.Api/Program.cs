using Auth.Api.Endpoints;
using Auth.Api.Middlewares;
using Auth.Infrastructure;
using Auth.Infrastructure.Persistence;
using Common.Extensions;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add OpenAPI / Swagger
builder.Services.AddSwaggerWithJwt("Auth Service API");

// Add Authentication
builder.Services.AddJwtAuthentication(builder.Configuration);

// Add validation
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

// Add Infrastructure layer (DB, repos, JWT, MassTransit, handlers)
builder.Services.AddInfrastructure(builder.Configuration);

// Add service health checks
builder.Services.AddServiceHealthChecks(builder.Configuration);

var app = builder.Build();

// Add global exception middleware
app.UseMiddleware<ExceptionHandlingMiddleware>();

// Automatic EF Core migration applying on docker start
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
    await dbContext.Database.MigrateAsync();
}

// Add Swagger
app.UseSwagger();
app.UseSwaggerUI();

// Required order: Authentication first, then Authorization, then MapEndpoints
app.UseAuthentication();
app.UseAuthorization();

app.MapServiceHealthChecks();
app.MapAuthEndpoints();

app.Run();