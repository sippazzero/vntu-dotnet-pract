using CarService.Api.DTOs;
using CarService.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace CarService.Api.Controllers;

/// <summary>Керує послугами автосервісу.</summary>
[ApiController]
[Route("api/services")]
public sealed class ServicesController : ControllerBase
{
    private readonly IServiceCatalog _catalog;

    public ServicesController(IServiceCatalog catalog) => _catalog = catalog;

    /// <summary>Повертає всі послуги, відсортовані за назвою.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ServiceDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ServiceDto>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await _catalog.GetAllAsync(cancellationToken));

    /// <summary>Повертає послугу за ідентифікатором.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<ServiceDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServiceDto>> GetById(int id, CancellationToken cancellationToken)
    {
        ServiceDto? service = await _catalog.GetByIdAsync(id, cancellationToken);
        return service is null ? NotFound() : Ok(service);
    }

    /// <summary>Створює послугу автосервісу.</summary>
    [HttpPost]
    [ProducesResponseType<ServiceDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ServiceDto>> Create(
        SaveServiceDto request,
        CancellationToken cancellationToken)
    {
        CatalogOperation<ServiceDto> result = await _catalog.CreateAsync(request, cancellationToken);
        if (result.Status == CatalogOperationStatus.NotFound)
        {
            return NotFound("Категорію послуг не знайдено.");
        }

        if (result.Status == CatalogOperationStatus.Conflict)
        {
            return Conflict(result.Message);
        }

        ServiceDto service = result.Value!;
        return CreatedAtAction(nameof(GetById), new { id = service.Id }, service);
    }

    /// <summary>Змінює послугу автосервісу.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        int id,
        SaveServiceDto request,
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

    /// <summary>Видаляє послугу автосервісу.</summary>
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
}
