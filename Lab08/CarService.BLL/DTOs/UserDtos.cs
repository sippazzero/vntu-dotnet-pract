using System.ComponentModel.DataAnnotations;

namespace CarService.BLL.DTOs;

public sealed record UserListItemDto(
    int Id,
    string Email,
    string Role,
    bool IsActive,
    DateTimeOffset CreatedAt);

public sealed record ChangeRoleDto
{
    [Required, RegularExpression(
        "^(Admin|Staff|Customer)$",
        ErrorMessage = "Роль має бути Admin, Staff або Customer.")]
    public required string Role { get; init; }
}
