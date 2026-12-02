using CarService.Api.DTOs;
using CarService.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace CarService.Api.Controllers;

/// <summary>Керує категоріями послуг і переліком послуг у категорії.</summary>
[ApiController]
[Route("api/service-categories")]
public sealed class ServiceCategoriesController : ControllerBase
{
    private readonly IServiceCategoryCatalog _catalog;

    public ServiceCategoriesController(IServiceCategoryCatalog catalog) => _catalog = catalog;

    /// <summary>Повертає всі категорії послуг.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ServiceCategoryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ServiceCategoryDto>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await _catalog.GetAllAsync(cancellationToken));

    /// <summary>Повертає категорію за ідентифікатором.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<ServiceCategoryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServiceCategoryDto>> GetById(int id, CancellationToken cancellationToken)
    {
        ServiceCategoryDto? category = await _catalog.GetByIdAsync(id, cancellationToken);
        return category is null ? NotFound() : Ok(category);
    }

    /// <summary>Створює категорію послуг.</summary>
    [HttpPost]
    [ProducesResponseType<ServiceCategoryDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ServiceCategoryDto>> Create(
        SaveServiceCategoryDto request,
        CancellationToken cancellationToken)
    {
        CatalogOperation<ServiceCategoryDto> result = await _catalog.CreateAsync(request, cancellationToken);
        if (result.Status == CatalogOperationStatus.Conflict)
        {
            return Conflict(result.Message);
        }

        ServiceCategoryDto category = result.Value!;
        return CreatedAtAction(nameof(GetById), new { id = category.Id }, category);
    }

    /// <summary>Змінює категорію послуг.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        int id,
        SaveServiceCategoryDto request,
        CancellationToken cancellationToken)
    {
        CatalogOperation<bool> result = await _catalog.UpdateAsync(id, request, cancellationToken);
        if (result.Status == CatalogOperationStatus.NotFound)
        {
            return NotFound();
        }

        return result.Status == CatalogOperationStatus.Conflict
            ? Conflict(result.Message)
            : NoContent();
    }

    /// <summary>Видаляє категорію, якщо в ній немає послуг.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        CatalogOperation<bool> result = await _catalog.DeleteAsync(id, cancellationToken);
        if (result.Status == CatalogOperationStatus.NotFound)
        {
            return NotFound();
        }

        return result.Status == CatalogOperationStatus.Conflict
            ? Conflict(result.Message)
            : NoContent();
    }

    /// <summary>Повертає послуги категорії, відсортовані за кодом.</summary>
    [HttpGet("{id:int}/services")]
    [ProducesResponseType<IReadOnlyList<ServiceDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ServiceDto>>> GetServices(
        int id,
        CancellationToken cancellationToken)
    {
        CatalogOperation<IReadOnlyList<ServiceDto>> result =
            await _catalog.GetServicesAsync(id, cancellationToken);
        return result.Status == CatalogOperationStatus.NotFound
            ? NotFound()
            : Ok(result.Value);
    }
}
