using System;
using System.Threading;
using System.Threading.Tasks;

namespace DesktopApp.Services.Auth;

public sealed class InMemoryTokenStore : ITokenStore
{
    public string? AccessToken { get; private set; }
    public string? RefreshToken { get; private set; }
    public event Action? SessionExpired;

    public async Task LoadAsync(CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    public void SetTokens(string accessToken, string refreshToken)
    {
        AccessToken = accessToken;
        RefreshToken = refreshToken;
    }

    public void Clear()
    {
        AccessToken = null;
        RefreshToken = null;
    }
}