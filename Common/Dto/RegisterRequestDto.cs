namespace Common.Dto;

public record RegisterRequestDto(
    string Username,
    string Password,
    string Name);