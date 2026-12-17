using Auth.Api.Endpoints;
using Auth.Api.Middlewares;
using Auth.Infrastructure;
using Auth.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add OpenAPI / Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add Infrastructure layer (DB, repos, JWT, MassTransit, handlers)
builder.Services.AddInfrastructure(builder.Configuration);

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

// Add endpoints
app.MapAuthEndpoints();

app.Run();