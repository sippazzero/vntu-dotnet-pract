using System.ComponentModel.DataAnnotations;

namespace CarService.Api.DTOs;

/// <summary>Автосервісна категорія, повернена API.</summary>
public sealed record ServiceCategoryDto(int Id, string Name, string? Description);

/// <summary>Дані для створення або зміни категорії послуг.</summary>
public sealed record SaveServiceCategoryDto
{
    /// <summary>Назва категорії.</summary>
    [Required, StringLength(100)]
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
    [Required, StringLength(10)]
    public required string Code { get; init; }

    /// <summary>Назва послуги.</summary>
    [Required, StringLength(100)]
    public required string Name { get; init; }

    /// <summary>Ціна послуги.</summary>
    [Range(0.01, 999999999)]
    public decimal Price { get; init; }

    /// <summary>Кількість нормогодин.</summary>
    [Range(0.01, 999999)]
    public decimal NormHours { get; init; }
}
