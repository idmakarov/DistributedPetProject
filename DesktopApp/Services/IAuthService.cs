using System;
using System.Threading;
using System.Threading.Tasks;
using Common.Contracts;
using Common.Contracts.Auth;

namespace DesktopApp.Services;

public interface IAuthService
{
    public UserDto? CurrentUser { get; }
    public bool IsAuthenticated { get; }
    public event Action? AuthStateChanged;

    public Task LoginAsync(string username, string password, CancellationToken ct = default);
    public Task RegisterAndLoginAsync(string username, string name, string password, CancellationToken ct = default);
    public Task LogoutAsync(CancellationToken ct = default);
    public Task<UserDto> FetchMeAsync(CancellationToken ct = default);
}