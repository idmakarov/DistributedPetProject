using System;
using System.Threading;
using System.Threading.Tasks;
using Common.Contracts;
using Common.Contracts.Auth;
using CommunityToolkit.Mvvm.ComponentModel;

namespace DesktopApp.Services;

public partial class AuthService(IApiClient apiClient) : ObservableObject, IAuthService
{
    private const string AuthApiUrl = "api/auth";
    private string? _refreshToken;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAuthenticated))]
    public partial UserDto? CurrentUser { get; private set; }

    public bool IsAuthenticated => CurrentUser is not null;

    public event Action? AuthStateChanged;

    public async Task LoginAsync(string username, string password, CancellationToken ct = default)
    {
        var response = await apiClient.PostAsync<LoginRequestDto, LoginResponseDto>(
            $"{AuthApiUrl}/login",
            new LoginRequestDto(username, password),
            ct);

        apiClient.SetBearerToken(response.AccessToken);
        
        _refreshToken = response.RefreshToken;
        CurrentUser = await FetchMeAsync(ct); // here comes the avatar
        AuthStateChanged?.Invoke();
    }

    public async Task RegisterAndLoginAsync(string username, string name, string password, CancellationToken ct = default)
    {
        await apiClient.PostAsync<RegisterRequestDto, RegisterResponseDto>(
            $"{AuthApiUrl}/register",
            new RegisterRequestDto(username, name, password),
            ct);

        await LoginAsync(username, password, ct);
    }

    public async Task LogoutAsync(CancellationToken ct = default)
    {
        try
        {
            var body = new LogoutRequestDto(_refreshToken ?? string.Empty);
            await apiClient.PostAsync<LogoutRequestDto, LogoutResponseDto>($"{AuthApiUrl}/logout", body, ct);
        }
        finally
        {
            apiClient.SetBearerToken(null);
            _refreshToken = null;
            CurrentUser = null;
            AuthStateChanged?.Invoke();
        }
    }

    public async Task<UserDto> FetchMeAsync(CancellationToken ct)
    {
        var response = await apiClient.GetAsync<UserDto>($"{AuthApiUrl}/me", ct);
        return response;
    }
}