namespace CarService.Api.DTOs;

/// <summary>Клієнт у списку для Staff та Admin.</summary>
public sealed record ClientListItemDto(
    int Id,
    string FullName,
    string Phone,
    string? Email,
    int WorkOrdersCount);
