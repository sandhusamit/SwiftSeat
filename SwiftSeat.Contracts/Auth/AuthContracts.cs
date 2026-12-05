using System.ComponentModel.DataAnnotations;
using SwiftSeat.Contracts.Users;

namespace SwiftSeat.Contracts.Auth;

public class LoginRequest
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public record AuthResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    UserDto User
);
