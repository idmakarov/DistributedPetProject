namespace Common.Dto;

public record RegisterRequestDto(
    string Login,
    string Password,
    string Name);