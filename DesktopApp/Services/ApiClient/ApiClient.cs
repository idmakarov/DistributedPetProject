using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using DesktopApp.Models;

namespace DesktopApp.Services.ApiClient;

public class ApiClient(HttpClient httpClient) : IApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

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

    private static async Task<T> ReadJsonAsync<T>(HttpResponseMessage response, CancellationToken ct)
    {
        await EnsureSuccessAsync(response, ct);

        var rawContent = await response.Content.ReadAsStringAsync(ct);

        if (rawContent.TrimStart().StartsWith('<'))
        {
            throw new InvalidOperationException("Server has returned HTML instead of JSON.");
        }

        return JsonSerializer.Deserialize<T>(rawContent, JsonOptions)
               ?? throw new InvalidOperationException("Empty response from server.");
    }
    
    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode)
            return;

        var rawContent = await response.Content.ReadAsStringAsync(ct);

        if (string.IsNullOrWhiteSpace(rawContent))
            throw new ApiException(
                response.StatusCode,
                "Server error",
                $"API error ({(int)response.StatusCode}): {response.ReasonPhrase}");
        try
        {
            var problem = JsonSerializer.Deserialize<ApiProblemDetails>(rawContent, JsonOptions);
            if (problem is not null && (!string.IsNullOrWhiteSpace(problem.Detail) || problem.Errors?.Count > 0))
            {
                var message = !string.IsNullOrWhiteSpace(problem.Detail)
                    ? problem.Detail
                    : problem.Title ?? "Error occured while executing request.";

                throw new ApiException(
                    response.StatusCode,
                    problem.Title ?? "Error",
                    message,
                    problem.Errors);
            }
        }
        catch (JsonException)
        {
            // If server returned ordinary text from proxy (not JSON) — go further
        }

        throw new ApiException(
            response.StatusCode,
            "Server error",
            $"API error ({(int)response.StatusCode}): {response.ReasonPhrase}");
    }
}