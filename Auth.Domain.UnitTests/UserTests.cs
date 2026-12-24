using Auth.Domain.Entities;
using Auth.Domain.Events;

namespace Auth.Domain.UnitTests;

public sealed class UserTests
{
    private const string ValidUsername = "User@Example.com ";
    private const string NormalizedUsername = "user@example.com";
    private const string ValidPasswordHash = "hashed_password_123";
    private const string IpAddress = "192.168.1.10";

    #region Register

    [Fact]
    public void Register_WithValidData_ShouldCreateUserAndRaiseDomainEvent()
    {
        // Act
        var user = User.Register(ValidUsername, ValidPasswordHash);

        // Assert
        Assert.NotEqual(Guid.Empty, user.Id);
        Assert.Equal(NormalizedUsername, user.Username);
        Assert.Equal(ValidPasswordHash, user.PasswordHash);
        Assert.Empty(user.RefreshTokens);

        var domainEvent = Assert.Single(user.DomainEvents);
        var registeredEvent = Assert.IsType<UserRegisteredDomainEvent>(domainEvent);
        Assert.Equal(user.Id, registeredEvent.UserId);
        Assert.Equal(NormalizedUsername, registeredEvent.Username);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Register_WithEmptyUsername_ShouldThrowDomainException(string invalidUsername)
    {
        // Act & Assert
        Assert.Throws<DomainException>(() => User.Register(invalidUsername, ValidPasswordHash));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Register_WithEmptyPasswordHash_ShouldThrowDomainException(string invalidHash)
    {
        // Act & Assert
        Assert.Throws<DomainException>(() => User.Register(ValidUsername, invalidHash));
    }

    #endregion

    #region Login

    [Fact]
    public void Login_ShouldAddActiveRefreshTokenAndRaiseDomainEvent()
    {
        // Arrange
        var user = User.Register(ValidUsername, ValidPasswordHash);
        user.ClearDomainEvents();
        var expiresAt = DateTime.UtcNow.AddDays(7);

        // Act
        var token = user.Login("refresh_token_1", expiresAt, IpAddress);

        // Assert
        Assert.Single(user.RefreshTokens);
        Assert.Equal("refresh_token_1", token.Token);
        Assert.True(token.IsActive);

        var domainEvent = Assert.Single(user.DomainEvents);
        var loggedInEvent = Assert.IsType<UserLoggedInDomainEvent>(domainEvent);
        Assert.Equal(user.Id, loggedInEvent.UserId);
        Assert.Equal(IpAddress, loggedInEvent.IpAddress);
    }

    [Fact]
    public void Login_ShouldRemoveExpiredRefreshTokens()
    {
        // Arrange
        var user = User.Register(ValidUsername, ValidPasswordHash);
        user.Login("expired_token", DateTime.UtcNow.AddMinutes(-1), IpAddress);

        // Act
        user.Login("fresh_token", DateTime.UtcNow.AddDays(7), IpAddress);

        // Assert
        var activeToken = Assert.Single(user.RefreshTokens);
        Assert.Equal("fresh_token", activeToken.Token);
    }

    #endregion

    #region RefreshSession

    [Fact]
    public void RefreshSession_WithActiveToken_ShouldRevokeOldAndCreateNewToken()
    {
        // Arrange
        var user = User.Register(ValidUsername, ValidPasswordHash);
        var oldToken = user.Login("old_token", DateTime.UtcNow.AddDays(7), IpAddress);
        user.ClearDomainEvents();

        // Act
        var newToken = user.RefreshSession("old_token", "new_token", DateTime.UtcNow.AddDays(7), IpAddress);

        // Assert
        Assert.False(oldToken.IsActive);
        Assert.NotNull(oldToken.RevokedAtUtc);

        Assert.True(newToken.IsActive);
        Assert.Equal("new_token", newToken.Token);
        Assert.Equal(2, user.RefreshTokens.Count);

        var domainEvent = Assert.Single(user.DomainEvents);
        var refreshedEvent = Assert.IsType<TokenRefreshedDomainEvent>(domainEvent);
        Assert.Equal(user.Id, refreshedEvent.UserId);
        Assert.Equal(IpAddress, refreshedEvent.IpAddress);
    }

    [Fact]
    public void RefreshSession_WithNonExistentToken_ShouldThrowDomainException()
    {
        // Arrange
        var user = User.Register(ValidUsername, ValidPasswordHash);

        // Act & Assert
        Assert.Throws<DomainException>(() =>
            user.RefreshSession("unknown_token", "new_token", DateTime.UtcNow.AddDays(7), IpAddress));
    }

    [Fact]
    public void RefreshSession_WithAlreadyRevokedToken_ShouldThrowDomainException()
    {
        // Arrange
        var user = User.Register(ValidUsername, ValidPasswordHash);
        user.Login("token_1", DateTime.UtcNow.AddDays(7), IpAddress);
        user.Logout("token_1");

        // Act & Assert
        Assert.Throws<DomainException>(() =>
            user.RefreshSession("token_1", "token_2", DateTime.UtcNow.AddDays(7), IpAddress));
    }

    [Fact]
    public void RefreshSession_WithExpiredToken_ShouldThrowDomainException()
    {
        // Arrange
        var user = User.Register(ValidUsername, ValidPasswordHash);
        user.Login("expired_token", DateTime.UtcNow.AddMinutes(-5), IpAddress);

        // Act & Assert
        Assert.Throws<DomainException>(() =>
            user.RefreshSession("expired_token", "new_token", DateTime.UtcNow.AddDays(7), IpAddress));
    }

    #endregion

    #region Logout

    [Fact]
    public void Logout_WithActiveToken_ShouldRevokeTokenAndRaiseDomainEvent()
    {
        // Arrange
        var user = User.Register(ValidUsername, ValidPasswordHash);
        var token = user.Login("active_token", DateTime.UtcNow.AddDays(7), IpAddress);
        user.ClearDomainEvents();

        // Act
        user.Logout("active_token");

        // Assert
        Assert.False(token.IsActive);
        Assert.NotNull(token.RevokedAtUtc);

        var domainEvent = Assert.Single(user.DomainEvents);
        var loggedOutEvent = Assert.IsType<UserLoggedOutDomainEvent>(domainEvent);
        Assert.Equal(user.Id, loggedOutEvent.UserId);
    }

    [Fact]
    public void Logout_WithUnknownOrAlreadyRevokedToken_ShouldThrowDomainException()
    {
        // Arrange
        var user = User.Register(ValidUsername, ValidPasswordHash);
        user.Login("active_token", DateTime.UtcNow.AddDays(7), IpAddress);
        user.Logout("active_token");

        // Act & Assert
        Assert.Throws<DomainException>(() => user.Logout("active_token"));
        Assert.Throws<DomainException>(() => user.Logout("non_existent_token"));
    }

    #endregion
}