using System;
using System.Threading;
using System.Threading.Tasks;

namespace DesktopApp.Services.Auth;

public interface ITokenStore
{
    string? AccessToken { get; }
    string? RefreshToken { get; }
    event Action? SessionExpired;
    
    Task LoadAsync(CancellationToken ct = default);
    void SetTokens(string accessToken, string refreshToken);
    void Clear();
}