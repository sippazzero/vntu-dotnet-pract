using System.ComponentModel.DataAnnotations;

namespace CarService.Api.DTOs;

/// <summary>Автосервісна категорія, повернена API.</summary>
public sealed record ServiceCategoryDto(int Id, string Name, string? Description);

/// <summary>Дані для створення або зміни категорії послуг.</summary>
public sealed record SaveServiceCategoryDto
{
    /// <summary>Назва категорії.</summary>
    [Required, StringLength(100, MinimumLength = 2)]
    public required string Name { get; init; }

    /// <summary>Необов'язковий опис категорії.</summary>
    [StringLength(500)]
    public string? Description { get; init; }
}

/// <summary>Послуга автосервісу, повернена API.</summary>
public sealed record ServiceDto(
    int Id,
    int ServiceCategoryId,
    string CategoryName,
    string Code,
    string Name,
    decimal Price,
    decimal NormHours);

/// <summary>Дані для створення або зміни послуги автосервісу.</summary>
public sealed record SaveServiceDto
{
    /// <summary>Ідентифікатор категорії послуги.</summary>
    [Range(1, int.MaxValue)]
    public int ServiceCategoryId { get; init; }

    /// <summary>Унікальний код послуги.</summary>
    [Required, RegularExpression(@"^[A-Z]{2}-\d{3}$",
        ErrorMessage = "Код послуги має формат EN-001.")]
    public required string Code { get; init; }

    /// <summary>Назва послуги.</summary>
    [Required, StringLength(100, MinimumLength = 2)]
    public required string Name { get; init; }

    /// <summary>Ціна послуги.</summary>
    [Range(0.01, 999999999)]
    public decimal Price { get; init; }

    /// <summary>Кількість нормогодин.</summary>
    [Range(0.1, 40)]
    public decimal NormHours { get; init; }
}

/// <summary>Параметри фільтрації та сортування послуг.</summary>
public sealed record ServiceQuery
{
    /// <summary>Ідентифікатор категорії.</summary>
    [Range(1, int.MaxValue)]
    public int? CategoryId { get; init; }

    /// <summary>Пошук за назвою або кодом послуги.</summary>
    [StringLength(100)]
    public string? Search { get; init; }

    /// <summary>Поле сортування: price або normHours.</summary>
    [RegularExpression("^(price|normHours)$",
        ErrorMessage = "SortBy має бути price або normHours.")]
    public string SortBy { get; init; } = "price";

    /// <summary>Номер сторінки, починаючи з 1.</summary>
    [Range(1, int.MaxValue)]
    public int Page { get; init; } = 1;

    /// <summary>Кількість записів на сторінці.</summary>
    [Range(1, 50)]
    public int PageSize { get; init; } = 10;

    /// <summary>Сортувати за спаданням.</summary>
    public bool Desc { get; init; }
}

/// <summary>Рядок каталогу послуг.</summary>
public sealed record ServiceListItemDto(
    int Id,
    string Code,
    string Name,
    string CategoryName,
    decimal Price,
    decimal NormHours);

/// <summary>Повна картка послуги.</summary>
public sealed record ServiceDetailsDto(
    int Id,
    int ServiceCategoryId,
    string CategoryName,
    string Code,
    string Name,
    decimal Price,
    decimal NormHours);
