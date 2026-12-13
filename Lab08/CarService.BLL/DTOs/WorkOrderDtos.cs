using System.ComponentModel.DataAnnotations;
using CarService.DAL.Entities;

namespace CarService.BLL.DTOs;

public sealed record WorkOrderQuery
{
    [Range(1, int.MaxValue)]
    public int? ClientId { get; init; }

    public WorkOrderStatus? Status { get; init; }

    [StringLength(10)]
    public string? PlateNumber { get; init; }

    [Range(1, int.MaxValue)]
    public int Page { get; init; } = 1;

    [Range(1, 50)]
    public int PageSize { get; init; } = 10;

    public bool Desc { get; init; }
}

public sealed record WorkOrderListItemDto(
    int Id,
    string ClientName,
    string CarModel,
    string PlateNumber,
    WorkOrderStatus Status,
    DateTimeOffset CreatedAt,
    int LineCount,
    decimal Total);

public sealed record WorkOrderLineDto(
    int Id,
    int ServiceId,
    string ServiceCode,
    string ServiceName,
    decimal Price,
    string? Comment);

public sealed record WorkOrderDetailsDto(
    int Id,
    int ClientId,
    string ClientName,
    string CarModel,
    string PlateNumber,
    WorkOrderStatus Status,
    DateTimeOffset CreatedAt,
    IReadOnlyList<WorkOrderLineDto> Lines,
    decimal Total);

public sealed record CreateWorkOrderDto
{
    [Range(1, int.MaxValue)]
    public int? ClientId { get; init; }

    [Required, StringLength(100, MinimumLength = 2)]
    public required string CarModel { get; init; }

    [Required, RegularExpression(
        @"^[A-ZА-ЯІЇЄ]{2}\d{4}[A-ZА-ЯІЇЄ]{2}$",
        ErrorMessage = "Держномер має формат АВ1234ВК.")]
    public required string PlateNumber { get; init; }
}

public sealed record SaveWorkOrderLineDto
{
    [Range(1, int.MaxValue)]
    public int ServiceId { get; init; }

    [StringLength(500)]
    public string? Comment { get; init; }
}

public sealed record UpdateWorkOrderLineDto
{
    [StringLength(500)]
    public string? Comment { get; init; }
}
