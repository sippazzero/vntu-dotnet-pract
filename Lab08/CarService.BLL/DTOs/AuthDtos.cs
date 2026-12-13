using System.ComponentModel.DataAnnotations;

namespace CarService.BLL.DTOs;

public sealed record RegisterDto
{
    [Required, EmailAddress, StringLength(100)]
    public required string Email { get; init; }

    [Required, StringLength(100, MinimumLength = 8)]
    public required string Password { get; init; }

    [Required, StringLength(100, MinimumLength = 2)]
    public required string FullName { get; init; }

    [Required, RegularExpression(@"^\+380\d{9}$")]
    public required string Phone { get; init; }
}

public sealed record LoginDto
{
    [Required, EmailAddress]
    public required string Email { get; init; }

    [Required]
    public required string Password { get; init; }
}

public sealed record TokenDto(string AccessToken, DateTimeOffset ExpiresAt);

public sealed record MeDto(
    int UserId,
    string Email,
    string Role,
    int? ClientId,
    string? FullName);
