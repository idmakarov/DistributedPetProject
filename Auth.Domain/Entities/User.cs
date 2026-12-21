using Auth.Domain.Events;
using Auth.Domain.Primitives;

namespace Auth.Domain.Entities;

public sealed class User : Entity
{
    private readonly List<RefreshToken> _refreshTokens = [];

    private User() { } // For EF Core

    private User(Guid id, string username, string passwordHash)
    {
        Id = id;
        Username = username;
        PasswordHash = passwordHash;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public string Username { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public DateTime CreatedAtUtc { get; private set; }

    public IReadOnlyCollection<RefreshToken> RefreshTokens => _refreshTokens.AsReadOnly();

    // Factory sign up method
    public static User Register(string username, string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(username))
            throw new DomainException("Username is required.");

        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new DomainException("Password hash is required.");

        var normalizedUsername = username.Trim().ToLowerInvariant();
        var user = new User(Guid.NewGuid(), normalizedUsername, passwordHash);

        user.RaiseDomainEvent(new UserRegisteredDomainEvent(
            user.Id,
            user.Username,
            DateTime.UtcNow));

        return user;
    }

    // Login business method
    public RefreshToken Login(string refreshTokenValue, DateTime expiresAtUtc, string ipAddress)
    {
        // Optional: remove old tokens to keep DB clean
        _refreshTokens.RemoveAll(t => !t.IsActive);

        var refreshToken = new RefreshToken(Id, refreshTokenValue, expiresAtUtc);
        _refreshTokens.Add(refreshToken);

        RaiseDomainEvent(new UserLoggedInDomainEvent(
            Id,
            ipAddress,
            DateTime.UtcNow));

        return refreshToken;
    }

    // Logout business method (revoke certain token)
    public void Logout(string refreshTokenValue)
    {
        var token = _refreshTokens.SingleOrDefault(t => t.Token == refreshTokenValue);

        if (token is null || !token.IsActive)
            throw new DomainException("Session not found or closed already.");

        token.Revoke();

        RaiseDomainEvent(new UserLoggedOutDomainEvent(
            Id,
            DateTime.UtcNow));
    }
    
    // Refresh token business method
    public RefreshToken RefreshSession(
        string oldRefreshTokenValue,
        string newRefreshTokenValue,
        DateTime newExpiresAtUtc,
        string ipAddress)
    {
        var existingToken = _refreshTokens.SingleOrDefault(t => t.Token == oldRefreshTokenValue);

        if (existingToken is null || !existingToken.IsActive)
            throw new DomainException("Refresh токен недействителен или истек.");

        // Revoke used token (protection against reusage)
        existingToken.Revoke();

        // Remove expired tokens
        _refreshTokens.RemoveAll(t => !t.IsActive && t.Id != existingToken.Id);

        // Create new token
        var newRefreshToken = new RefreshToken(Id, newRefreshTokenValue, newExpiresAtUtc);
        _refreshTokens.Add(newRefreshToken);

        RaiseDomainEvent(new TokenRefreshedDomainEvent(
            Id,
            ipAddress,
            DateTime.UtcNow));

        return newRefreshToken;
    }
}