using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.DataProtection;

namespace DesktopApp.Services.Auth;

public sealed class PersistentTokenStore : ITokenStore
{
    private readonly IDataProtector _protector;
    private readonly string _filePath;
    private readonly Lock _fileLock = new();

    public string? AccessToken { get; private set; }
    public string? RefreshToken { get; private set; }

    public event Action? SessionExpired;

    public PersistentTokenStore(IDataProtectionProvider protectionProvider, string appName = "DistributedPetClient")
    {
        _protector = protectionProvider.CreateProtector("AuthTokens.v1");

        // Cross-platform path: ~/.local/share/DistributedPetClient on Linux
        // or %LocalAppData%\DistributedPetClient on Windows
        var appDataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            appName);

        Directory.CreateDirectory(appDataDir);
        _filePath = Path.Combine(appDataDir, "session.dat");
    }

    public async Task LoadAsync(CancellationToken ct = default)
    {
        if (!File.Exists(_filePath))
            return;

        try
        {
            var protectedData = await File.ReadAllTextAsync(_filePath, ct);
            var json = _protector.Unprotect(protectedData);
            var tokens = JsonSerializer.Deserialize<StoredTokens>(json);

            if (tokens is not null)
            {
                AccessToken = tokens.AccessToken;
                RefreshToken = tokens.RefreshToken;
            }
        }
        catch
        {
            // If file is broken or encoding keys were changed - clear session
            Clear();
        }
    }

    public void SetTokens(string accessToken, string refreshToken)
    {
        AccessToken = accessToken;
        RefreshToken = refreshToken;
        SaveToDisk();
    }

    public void Clear()
    {
        var hadSession = !string.IsNullOrWhiteSpace(RefreshToken);

        AccessToken = null;
        RefreshToken = null;

        lock (_fileLock)
        {
            if (File.Exists(_filePath))
                File.Delete(_filePath);
        }

        if (hadSession)
            SessionExpired?.Invoke();
    }

    private void SaveToDisk()
    {
        var json = JsonSerializer.Serialize(new StoredTokens(AccessToken, RefreshToken));
        var protectedData = _protector.Protect(json);

        lock (_fileLock)
        {
            File.WriteAllText(_filePath, protectedData);
        }
    }

    private sealed record StoredTokens(string? AccessToken, string? RefreshToken);
}