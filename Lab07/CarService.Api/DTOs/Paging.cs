using System.ComponentModel.DataAnnotations;

namespace CarService.Api.DTOs;

/// <summary>Параметри пагінації списку.</summary>
public sealed record PageQuery
{
    /// <summary>Номер сторінки, починаючи з 1.</summary>
    [Range(1, int.MaxValue)]
    public int Page { get; init; } = 1;

    /// <summary>Кількість записів на сторінці.</summary>
    [Range(1, 50)]
    public int PageSize { get; init; } = 10;
}

/// <summary>Сторінка результатів списку.</summary>
public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);
