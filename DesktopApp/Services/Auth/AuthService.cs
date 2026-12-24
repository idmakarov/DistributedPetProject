using System;
using System.Threading;
using System.Threading.Tasks;
using Common.Contracts.Auth;
using CommunityToolkit.Mvvm.ComponentModel;
using DesktopApp.Services.ApiClient;
using Microsoft.Extensions.DependencyInjection;

namespace DesktopApp.Services.Auth;

public partial class AuthService(
    [FromKeyedServices("Auth")] IApiClient authApi,
    ITokenStore tokenStore) : ObservableObject, IAuthService
{
    private const string AuthApiUrl = "api/auth";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAuthenticated))]
    public partial UserDto? CurrentUser { get; private set; }

    public bool IsAuthenticated => CurrentUser is not null;

    public event Action? AuthStateChanged;

    public async Task LoginAsync(string username, string password, CancellationToken ct = default)
    {
        var response = await authApi.PostAsync<LoginRequestDto, LoginResponseDto>(
            $"{AuthApiUrl}/login",
            new LoginRequestDto(username, password),
            ct);

        tokenStore.SetTokens(response.AccessToken, response.RefreshToken);
        
        CurrentUser = await FetchMeAsync(ct);
        AuthStateChanged?.Invoke();
    }

    public async Task RegisterAndLoginAsync(string username, string name, string password, CancellationToken ct = default)
    {
        await authApi.PostAsync<RegisterRequestDto, RegisterResponseDto>(
            $"{AuthApiUrl}/register",
            new RegisterRequestDto(username, password),
            ct);

        await LoginAsync(username, password, ct);
    }

    public async Task LogoutAsync(CancellationToken ct = default)
    {
        try
        {
            var body = new LogoutRequestDto(tokenStore.RefreshToken ?? string.Empty);
            await authApi.PostAsync<LogoutRequestDto, LogoutResponseDto>($"{AuthApiUrl}/logout", body, ct);
        }
        finally
        {
            tokenStore.Clear();
            CurrentUser = null;
            AuthStateChanged?.Invoke();
        }
    }

    public async Task<UserDto> FetchMeAsync(CancellationToken ct)
    {
        var response = await authApi.GetAsync<UserDto>($"{AuthApiUrl}/me", ct);
        return response;
    }
}