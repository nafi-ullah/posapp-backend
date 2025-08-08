namespace posapp.Dtos;

public record LoginDto(string Username, string Password);
public record TokenDto(string AccessToken);

public record LoginResponseDto(
    string AccessToken,
    long UserId,
    string Username,
    string Role,
    bool IsActive
);
