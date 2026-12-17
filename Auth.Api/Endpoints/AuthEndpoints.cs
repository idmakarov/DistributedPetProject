using Auth.Application.Features.Login;
using Auth.Application.Features.Logout;
using Auth.Application.Features.Register;
using Common.Dto;

namespace Auth.Api.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/login", async (
            LoginRequestDto request,
            LoginHandler handler,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            var ipAddress = httpContext.Connection.RemoteIpAddress?.ToString();
            var command = new LoginCommand(request.Username, request.Password, ipAddress);

            var response = await handler.HandleAsync(command, ct);
            return Results.Ok(response);
        });
        
        app.MapPost("/api/auth/register", async (
            RegisterRequestDto request,
            RegisterHandler handler,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            var ipAddress = httpContext.Connection.RemoteIpAddress?.ToString();
            var command = new RegisterCommand(request.Username, request.Password, ipAddress);
            
            var response = await handler.HandleAsync(command, ct);
            return Results.Created($"/api/users/{response.UserId}", response);
        });

        app.MapPost("/api/auth/logout", async (
            LogoutRequestDto request,
            LogoutHandler handler,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            var ipAddress = httpContext.Connection.RemoteIpAddress?.ToString();
            var response = await handler.HandleAsync(new LogoutCommand(request.RefreshToken, ipAddress), ct);
            return Results.Ok(response);
        });
    }
}