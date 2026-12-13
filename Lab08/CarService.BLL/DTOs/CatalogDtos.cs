using System.ComponentModel.DataAnnotations;

namespace CarService.BLL.DTOs;

public sealed record ServiceCategoryDto(int Id, string Name, string? Description);

public sealed record SaveServiceCategoryDto
{
    [Required, StringLength(100, MinimumLength = 2)]
    public required string Name { get; init; }

    [StringLength(500)]
    public string? Description { get; init; }
}

public sealed record ServiceDto(
    int Id,
    int ServiceCategoryId,
    string CategoryName,
    string Code,
    string Name,
    decimal Price,
    decimal NormHours);

public sealed record SaveServiceDto
{
    [Range(1, int.MaxValue)]
    public int ServiceCategoryId { get; init; }

    [Required, RegularExpression(@"^[A-Z]{2}-\d{3}$",
        ErrorMessage = "Код послуги має формат EN-001.")]
    public required string Code { get; init; }

    [Required, StringLength(100, MinimumLength = 2)]
    public required string Name { get; init; }

    [Range(0.01, 999999999)]
    public decimal Price { get; init; }

    [Range(0.1, 40)]
    public decimal NormHours { get; init; }
}

public sealed record ServiceQuery
{
    [Range(1, int.MaxValue)]
    public int? CategoryId { get; init; }

    [StringLength(100)]
    public string? Search { get; init; }

    [RegularExpression("^(price|normHours)$",
        ErrorMessage = "SortBy має бути price або normHours.")]
    public string SortBy { get; init; } = "price";

    [Range(1, int.MaxValue)]
    public int Page { get; init; } = 1;

    [Range(1, 50)]
    public int PageSize { get; init; } = 10;

    public bool Desc { get; init; }
}

public sealed record ServiceListItemDto(
    int Id,
    string Code,
    string Name,
    string CategoryName,
    decimal Price,
    decimal NormHours);

public sealed record ServiceDetailsDto(
    int Id,
    int ServiceCategoryId,
    string CategoryName,
    string Code,
    string Name,
    decimal Price,
    decimal NormHours);
