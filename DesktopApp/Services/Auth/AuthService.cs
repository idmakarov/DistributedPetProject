using System;
using System.Threading;
using System.Threading.Tasks;
using Common.Contracts.Auth;
using CommunityToolkit.Mvvm.ComponentModel;
using DesktopApp.Services.ApiClient;
using Microsoft.Extensions.DependencyInjection;

namespace DesktopApp.Services.Auth;

public partial class AuthService : ObservableObject, IAuthService
{
    private readonly IApiClient _authApi;
    private readonly ITokenStore _tokenStore;

    private const string AuthApiUrl = "api/auth";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAuthenticated))]
    public partial UserDto? CurrentUser { get; private set; }

    public bool IsAuthenticated => CurrentUser is not null;

    public event Action? AuthStateChanged;

    /// <inheritdoc/>
    public AuthService([FromKeyedServices("Auth")] IApiClient authApi,
        ITokenStore tokenStore)
    {
        _authApi = authApi;
        _tokenStore = tokenStore;

        _tokenStore.SessionExpired += OnSessionExpired;
    }

    private void OnSessionExpired()
    {
        if (CurrentUser is null)
            return;
        
        CurrentUser = null;
        AuthStateChanged?.Invoke();
    }
    
    public async Task<bool> TryRestoreSessionAsync(CancellationToken ct = default)
    {
        await _tokenStore.LoadAsync(ct);

        if (string.IsNullOrWhiteSpace(_tokenStore.RefreshToken))
            return false;

        try
        {
            var response = await _authApi.PostAsync<RefreshTokenRequestDto, RefreshTokenResponseDto>(
                $"{AuthApiUrl}/refresh",
                new RefreshTokenRequestDto(_tokenStore.RefreshToken),
                ct);

            _tokenStore.SetTokens(response.AccessToken, response.RefreshToken);

            CurrentUser = await FetchMeAsync(ct);
            AuthStateChanged?.Invoke();
            return true;
        }
        catch
        {
            _tokenStore.Clear();
            return false;
        }
    }

    public async Task LoginAsync(string username, string password, CancellationToken ct = default)
    {
        var response = await _authApi.PostAsync<LoginRequestDto, LoginResponseDto>(
            $"{AuthApiUrl}/login",
            new LoginRequestDto(username, password),
            ct);

        _tokenStore.SetTokens(response.AccessToken, response.RefreshToken);
        
        CurrentUser = await FetchMeAsync(ct);
        AuthStateChanged?.Invoke();
    }

    public async Task RegisterAndLoginAsync(string username, string password, CancellationToken ct = default)
    {
        await _authApi.PostAsync<RegisterRequestDto, RegisterResponseDto>(
            $"{AuthApiUrl}/register",
            new RegisterRequestDto(username, password),
            ct);

        await LoginAsync(username, password, ct);
    }

    public async Task LogoutAsync(CancellationToken ct = default)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(_tokenStore.RefreshToken))
            {
                var body = new LogoutRequestDto(_tokenStore.RefreshToken);
                await _authApi.PostAsync<LogoutRequestDto, LogoutResponseDto>($"{AuthApiUrl}/logout", body, ct);
            }
        }
        finally
        {
            _tokenStore.Clear(); // will trigger OnSessionExpired()
        }
    }

    public async Task<UserDto> FetchMeAsync(CancellationToken ct)
    {
        var response = await _authApi.GetAsync<UserDto>($"{AuthApiUrl}/me", ct);
        return response;
    }
}