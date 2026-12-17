using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace DesktopApp.Services;

public class ApiClient(HttpClient httpClient) : IApiClient
{
    public void SetBearerToken(string? token)
    {
        httpClient.DefaultRequestHeaders.Authorization = string.IsNullOrWhiteSpace(token)
            ? null
            : new AuthenticationHeaderValue("Bearer", token);
    }

    public async Task<TResponse> GetAsync<TResponse>(string endpoint, CancellationToken ct = default)
    {
        var response = await httpClient.GetAsync(endpoint, ct);
        return await ReadJsonAsync<TResponse>(response, ct);
    }

    public async Task<TResponse> PostAsync<TRequest, TResponse>(string endpoint, TRequest payload, CancellationToken ct = default)
    {
        var response = await httpClient.PostAsJsonAsync(endpoint, payload, ct);
        return await ReadJsonAsync<TResponse>(response, ct);
    }

    public async Task PostAsync(string endpoint, CancellationToken ct = default)
    {
        var response = await httpClient.PostAsync(endpoint, null, ct);
        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync(ct);
            throw new HttpRequestException($"API error ({(int)response.StatusCode}): {error}");
        }
    }

    private static async Task<T> ReadJsonAsync<T>(HttpResponseMessage response, CancellationToken ct)
    {
        var rawContent = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"API error ({(int)response.StatusCode}): {rawContent}");
        }

        if (rawContent.TrimStart().StartsWith('<'))
        {
            throw new InvalidOperationException("Server has returned HTML instead of JSON.");
        }

        return JsonSerializer.Deserialize<T>(rawContent)
               ?? throw new InvalidOperationException("Empty response from server.");
    }
}