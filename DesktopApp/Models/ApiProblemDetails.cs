using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace DesktopApp.Models;

// DTO to parse standard RFC 7807 response (ProblemDetails + ValidationProblem)
public sealed class ApiProblemDetails
{
    [JsonPropertyName("title")]
    public string? Title { get; init; }

    [JsonPropertyName("status")]
    public int? Status { get; init; }

    [JsonPropertyName("detail")]
    public string? Detail { get; init; }

    [JsonPropertyName("errors")]
    public Dictionary<string, string[]>? Errors { get; init; }
}