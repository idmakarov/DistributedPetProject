namespace Common.Contracts.Auth;

public record RegisterResponseDto(
    Guid UserId,
    DateTime CreatedAt);