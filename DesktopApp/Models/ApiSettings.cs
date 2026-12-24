namespace DesktopApp.Models;

public class ApiSettings
{
    public const string SectionName = "ApiSettings";

    public string AuthBaseUrl { get; init; } = string.Empty;
    public string AuditBaseUrl { get; init; } = string.Empty;
    public int TimeoutSeconds { get; init; } = 30;
}
