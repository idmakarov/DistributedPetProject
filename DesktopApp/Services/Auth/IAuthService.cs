using System;
using System.Threading;
using System.Threading.Tasks;
using Common.Contracts.Auth;

namespace DesktopApp.Services.Auth;

public interface IAuthService
{
    UserDto? CurrentUser { get; }
    bool IsAuthenticated { get; }
    event Action? AuthStateChanged;

    Task LoginAsync(string username, string password, CancellationToken ct = default);
    Task RegisterAndLoginAsync(string username, string password, CancellationToken ct = default);
    Task LogoutAsync(CancellationToken ct = default);
    Task<UserDto> FetchMeAsync(CancellationToken ct = default);
    Task<bool> TryRestoreSessionAsync(CancellationToken ct = default);
}