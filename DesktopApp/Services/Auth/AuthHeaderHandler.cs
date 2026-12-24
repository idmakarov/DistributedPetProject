using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Common.Contracts.Auth;

namespace DesktopApp.Services.Auth;

public sealed class AuthHeaderHandler(
    ITokenStore tokenStore,
    IHttpClientFactory httpClientFactory) : DelegatingHandler
{
    private static readonly SemaphoreSlim RefreshLock = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        // 1. Attach current AccessToken if available
        if (!string.IsNullOrWhiteSpace(tokenStore.AccessToken))
        {
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", tokenStore.AccessToken);
        }

        var response = await base.SendAsync(request, cancellationToken);

        // 2. If 401 Unauthorized and we have a RefreshToken, attempt to refresh
        if (response.StatusCode == HttpStatusCode.Unauthorized &&
            !string.IsNullOrWhiteSpace(tokenStore.RefreshToken))
        {
            var refreshed = await TryRefreshTokensAsync(cancellationToken);
            if (refreshed)
            {
                // Dispose the failed response and retry with the new AccessToken
                response.Dispose();

                request.Headers.Authorization =
                    new AuthenticationHeaderValue("Bearer", tokenStore.AccessToken);

                return await base.SendAsync(request, cancellationToken);
            }
        }

        return response;
    }

    private async Task<bool> TryRefreshTokensAsync(CancellationToken ct)
    {
        var previousAccessToken = tokenStore.AccessToken;
        await RefreshLock.WaitAsync(ct);

        try
        {
            // Check if another concurrent request already refreshed the token while we waited
            if (tokenStore.AccessToken != previousAccessToken &&
                !string.IsNullOrWhiteSpace(tokenStore.AccessToken))
            {
                return true;
            }

            if (string.IsNullOrWhiteSpace(tokenStore.RefreshToken))
                return false;

            // Use a clean client without AuthHeaderHandler to avoid infinite 401 loops
            var authClient = httpClientFactory.CreateClient("AuthAnonymous");
            var response = await authClient.PostAsJsonAsync(
                "/api/auth/refresh",
                new RefreshTokenRequestDto(tokenStore.RefreshToken),
                ct);

            if (!response.IsSuccessStatusCode)
            {
                tokenStore.Clear();
                return false;
            }

            var newTokens = await response.Content.ReadFromJsonAsync<RefreshTokenResponseDto>(ct);
            if (newTokens is null)
            {
                tokenStore.Clear();
                return false;
            }

            tokenStore.SetTokens(newTokens.AccessToken, newTokens.RefreshToken);
            return true;
        }
        finally
        {
            RefreshLock.Release();
        }
    }
}