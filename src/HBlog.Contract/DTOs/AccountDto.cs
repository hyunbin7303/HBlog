namespace HBlog.Contract.DTOs;
public class AccountDto
{
    public string Username { get; set; }
    public string Email { get; set;}
    public string Token { get; set; }
    public string RefreshToken { get; set; }
    /// <summary>Whether this person looks after the server.</summary>
    public bool IsAdmin { get; set; }
}