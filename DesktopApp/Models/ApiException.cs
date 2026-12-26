using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;

namespace DesktopApp.Models;

public sealed class ApiException : Exception
{
    public HttpStatusCode StatusCode { get; }
    public string Title { get; }
    public IReadOnlyDictionary<string, string[]> ValidationErrors { get; }

    public bool HasValidationErrors => ValidationErrors.Count > 0;

    public ApiException(
        HttpStatusCode statusCode,
        string title,
        string message,
        Dictionary<string, string[]>? validationErrors = null)
        : base(message)
    {
        StatusCode = statusCode;
        Title = title;
        ValidationErrors = validationErrors ?? new Dictionary<string, string[]>();
    }

    public string GetFormattedValidationErrors()
    {
        if (!HasValidationErrors)
            return Message;

        var lines = ValidationErrors
            .SelectMany(kvp => kvp.Value.Select(err => $"• {err}"));

        return string.Join(Environment.NewLine, lines);
    }
}