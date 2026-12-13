using System.ComponentModel.DataAnnotations;

namespace CarService.Api.DTOs;

/// <summary>Дані для реєстрації нового клієнта.</summary>
public sealed record RegisterDto
{
    /// <summary>Email користувача.</summary>
    [Required, EmailAddress, StringLength(100)]
    public required string Email { get; init; }

    /// <summary>Пароль довжиною від 8 символів.</summary>
    [Required, StringLength(100, MinimumLength = 8)]
    public required string Password { get; init; }

    /// <summary>Повне ім'я клієнта.</summary>
    [Required, StringLength(100, MinimumLength = 2)]
    public required string FullName { get; init; }

    /// <summary>Номер телефону у форматі +380XXXXXXXXX.</summary>
    [Required, RegularExpression(@"^\+380\d{9}$")]
    public required string Phone { get; init; }
}

/// <summary>Дані для входу користувача.</summary>
public sealed record LoginDto
{
    /// <summary>Email користувача.</summary>
    [Required, EmailAddress]
    public required string Email { get; init; }

    /// <summary>Пароль користувача.</summary>
    [Required]
    public required string Password { get; init; }
}

/// <summary>JWT-токен і час його завершення.</summary>
public sealed record TokenDto(string AccessToken, DateTimeOffset ExpiresAt);

/// <summary>Дані поточного користувача та його профілю клієнта.</summary>
public sealed record MeDto(
    int UserId,
    string Email,
    string Role,
    int? ClientId,
    string? FullName);
