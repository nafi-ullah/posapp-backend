namespace posapp.Dtos;

public record LoginDto(string Username, string Password);
public record TokenDto(string AccessToken);
