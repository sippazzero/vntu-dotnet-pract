using System.ComponentModel.DataAnnotations;
using CarService.DAL.Entities;

namespace CarService.Api.DTOs;

/// <summary>Параметри фільтрації та сортування замовлень.</summary>
public sealed record WorkOrderQuery
{
    /// <summary>Ідентифікатор клієнта.</summary>
    [Range(1, int.MaxValue)]
    public int? ClientId { get; init; }

    /// <summary>Статус замовлення.</summary>
    public WorkOrderStatus? Status { get; init; }

    /// <summary>Точний держномер автомобіля.</summary>
    [StringLength(10)]
    public string? PlateNumber { get; init; }

    /// <summary>Номер сторінки, починаючи з 1.</summary>
    [Range(1, int.MaxValue)]
    public int Page { get; init; } = 1;

    /// <summary>Кількість записів на сторінці.</summary>
    [Range(1, 50)]
    public int PageSize { get; init; } = 10;

    /// <summary>Сортувати за спаданням.</summary>
    public bool Desc { get; init; }
}

/// <summary>Рядок списку замовлень на ремонт.</summary>
public sealed record WorkOrderListItemDto(
    int Id,
    string ClientName,
    string CarModel,
    string PlateNumber,
    WorkOrderStatus Status,
    DateTimeOffset CreatedAt,
    int LineCount,
    decimal Total);

/// <summary>Робота у замовленні на ремонт.</summary>
public sealed record WorkOrderLineDto(
    int Id,
    int ServiceId,
    string ServiceCode,
    string ServiceName,
    decimal Price,
    string? Comment);

/// <summary>Повна картка замовлення на ремонт.</summary>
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

/// <summary>Дані для створення замовлення на ремонт.</summary>
public sealed record CreateWorkOrderDto
{
    /// <summary>Ідентифікатор клієнта.</summary>
    [Range(1, int.MaxValue)]
    public int? ClientId { get; init; }

    /// <summary>Модель автомобіля.</summary>
    [Required, StringLength(100, MinimumLength = 2)]
    public required string CarModel { get; init; }

    /// <summary>Держномер автомобіля.</summary>
    [Required, RegularExpression(
        @"^[A-ZА-ЯІЇЄ]{2}\d{4}[A-ZА-ЯІЇЄ]{2}$",
        ErrorMessage = "Держномер має формат АВ1234ВК.")]
    public required string PlateNumber { get; init; }
}

/// <summary>Дані для додавання або зміни роботи у замовленні.</summary>
public sealed record SaveWorkOrderLineDto
{
    /// <summary>Ідентифікатор послуги каталогу.</summary>
    [Range(1, int.MaxValue)]
    public int ServiceId { get; init; }

    /// <summary>Коментар до роботи.</summary>
    [StringLength(500)]
    public string? Comment { get; init; }
}

/// <summary>Дані для зміни коментаря до роботи у замовленні.</summary>
public sealed record UpdateWorkOrderLineDto
{
    /// <summary>Коментар до роботи.</summary>
    [StringLength(500)]
    public string? Comment { get; init; }
}
