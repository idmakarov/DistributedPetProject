namespace Common.Dto;

public record RegisterResponseDto(
    Guid UserId,
    DateTime CreatedAt);