namespace HBlog.Contract.DTOs;

public class LoginDto
{
    /// <summary>Username or email.</summary>
    public string UserName { get; set; }
    public string Password { get; set; }
}
public record RefreshTokenDto(string Token, string RefreshToken);