using System.ComponentModel.DataAnnotations;

namespace SwiftSeat.Contracts.Users;

public record UserDto(
    int UserId,
    string FullName,
    string Email,
    string Role,
    bool IsActive,
    DateTime CreatedAtUtc
);

public class CreateUserRequest
{
    [Required, MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(254)]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(12), MaxLength(128)]
    public string Password { get; set; } = string.Empty;
}

public class UpdateUserRequest
{
    [Required, MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(254)]
    public string Email { get; set; } = string.Empty;
}
