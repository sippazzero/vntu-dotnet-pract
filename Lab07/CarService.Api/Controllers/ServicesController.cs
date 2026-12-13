using CarService.Api.Auth;
using CarService.Api.DTOs;
using CarService.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace CarService.Api.Controllers;

/// <summary>Керує послугами автосервісу.</summary>
[ApiController]
[Route("api/services")]
[Authorize(Policy = Policies.AdminOnly)]
public sealed class ServicesController : ControllerBase
{
    private readonly IServiceCatalog _catalog;

    public ServicesController(IServiceCatalog catalog) => _catalog = catalog;

    /// <summary>Повертає сторінку послуг із фільтрами та сортуванням.</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<PagedResult<ServiceListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<ServiceListItemDto>>> GetAll(
        [FromQuery] ServiceQuery query,
        CancellationToken cancellationToken) =>
        Ok(await _catalog.GetAllAsync(query, cancellationToken));

    /// <summary>Повертає повну картку послуги.</summary>
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType<ServiceDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServiceDetailsDto>> GetById(
        int id,
        CancellationToken cancellationToken) =>
        Ok(await _catalog.GetByIdAsync(id, cancellationToken));

    /// <summary>Створює послугу автосервісу.</summary>
    [HttpPost]
    [ProducesResponseType<ServiceDetailsDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ServiceDetailsDto>> Create(
        SaveServiceDto request,
        CancellationToken cancellationToken)
    {
        ServiceDetailsDto service =
            await _catalog.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = service.Id }, service);
    }

    /// <summary>Змінює послугу автосервісу.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Update(
        int id,
        SaveServiceDto request,
        CancellationToken cancellationToken)
    {
        await _catalog.UpdateAsync(id, request, cancellationToken);
        return NoContent();
    }

    /// <summary>Видаляє послугу автосервісу.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken)
    {
        await _catalog.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
