using System.ComponentModel.DataAnnotations;

namespace CarService.Api.DTOs;

/// <summary>Користувач у списку адміністрування.</summary>
public sealed record UserListItemDto(
    int Id,
    string Email,
    string Role,
    bool IsActive,
    DateTimeOffset CreatedAt);

/// <summary>Дані для зміни ролі користувача.</summary>
public sealed record ChangeRoleDto
{
    /// <summary>Нова роль: Admin, Staff або Customer.</summary>
    [Required, RegularExpression(
        "^(Admin|Staff|Customer)$",
        ErrorMessage = "Роль має бути Admin, Staff або Customer.")]
    public required string Role { get; init; }
}
