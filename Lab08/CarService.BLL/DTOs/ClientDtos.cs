namespace CarService.BLL.DTOs;

public sealed record ClientListItemDto(
    int Id,
    string FullName,
    string Phone,
    string? Email,
    int WorkOrdersCount);
