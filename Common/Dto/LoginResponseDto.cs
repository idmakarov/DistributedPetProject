namespace Common.Dto;

public record LoginResponseDto(
    string AccessToken,
    string RefreshToken,
    Guid UserId);