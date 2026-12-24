using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Auth.Api.Validators;
using Auth.Application.Features.Login;
using Auth.Application.Features.Logout;
using Auth.Application.Features.Refresh;
using Auth.Application.Features.Register;
using Common.Contracts.Auth;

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
                var response = await handler.HandleAsync(request, ipAddress, ct);
                return Results.Ok(response);
            })
            .AddEndpointFilter<ValidationFilter<LoginRequestDto>>();
        
        app.MapPost("/api/auth/register", async (
            RegisterRequestDto request,
            RegisterHandler handler,
            HttpContext httpContext,
            CancellationToken ct) =>
            {
                var ipAddress = httpContext.Connection.RemoteIpAddress?.ToString();
                var response = await handler.HandleAsync(request, ipAddress, ct);
                return Results.Created($"/api/users/{response.UserId}", response);
            })
            .AddEndpointFilter<ValidationFilter<RegisterRequestDto>>();

        app.MapPost("/api/auth/logout", async (
            LogoutRequestDto request,
            LogoutHandler handler,
            HttpContext httpContext,
            CancellationToken ct) =>
            {
                var ipAddress = httpContext.Connection.RemoteIpAddress?.ToString();
                var response = await handler.HandleAsync(request, ipAddress, ct);
                return Results.Ok(response);
            })
            .AddEndpointFilter<ValidationFilter<LogoutRequestDto>>();
        
        app.MapPost("/api/auth/refresh", async (
            RefreshTokenRequestDto request,
            RefreshTokenHandler handler,
            HttpContext httpContext,
            CancellationToken ct) =>
            {
                var ipAddress = httpContext.Connection.RemoteIpAddress?.ToString();
                var tokens = await handler.HandleAsync(request, ipAddress, ct);
                return Results.Ok(tokens);
            })
            .AddEndpointFilter<ValidationFilter<RefreshTokenRequestDto>>();
        
        app.MapGet("/api/auth/me", (ClaimsPrincipal user) =>
            {
                var userId = user.FindFirstValue(JwtRegisteredClaimNames.Sub);
                var username = user.FindFirstValue(JwtRegisteredClaimNames.UniqueName);

                return userId is null
                    ? Results.Unauthorized()
                    : Results.Ok(new MeResponseDto(Id: userId, Username: username));
            })
            .RequireAuthorization(); // Close endpoint with JWT check
    }
}

