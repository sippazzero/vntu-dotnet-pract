using CarService.Api.Auth;
using CarService.Api.DTOs;
using CarService.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace CarService.Api.Controllers;

/// <summary>Керує категоріями послуг і переліком послуг у категорії.</summary>
[ApiController]
[Route("api/service-categories")]
[Authorize(Policy = Policies.AdminOnly)]
public sealed class ServiceCategoriesController : ControllerBase
{
    private readonly IServiceCategoryCatalog _catalog;

    public ServiceCategoriesController(IServiceCategoryCatalog catalog) =>
        _catalog = catalog;

    /// <summary>Повертає всі категорії послуг.</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<IReadOnlyList<ServiceCategoryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ServiceCategoryDto>>> GetAll(
        CancellationToken cancellationToken) =>
        Ok(await _catalog.GetAllAsync(cancellationToken));

    /// <summary>Повертає категорію за ідентифікатором.</summary>
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType<ServiceCategoryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServiceCategoryDto>> GetById(
        int id,
        CancellationToken cancellationToken) =>
        Ok(await _catalog.GetByIdAsync(id, cancellationToken));

    /// <summary>Створює категорію послуг.</summary>
    [HttpPost]
    [ProducesResponseType<ServiceCategoryDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ServiceCategoryDto>> Create(
        SaveServiceCategoryDto request,
        CancellationToken cancellationToken)
    {
        ServiceCategoryDto category =
            await _catalog.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = category.Id }, category);
    }

    /// <summary>Змінює категорію послуг.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Update(
        int id,
        SaveServiceCategoryDto request,
        CancellationToken cancellationToken)
    {
        await _catalog.UpdateAsync(id, request, cancellationToken);
        return NoContent();
    }

    /// <summary>Видаляє категорію, якщо в ній немає послуг.</summary>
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

    /// <summary>Повертає послуги категорії, відсортовані за кодом.</summary>
    [HttpGet("{id:int}/services")]
    [AllowAnonymous]
    [ProducesResponseType<IReadOnlyList<ServiceDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ServiceDto>>> GetServices(
        int id,
        CancellationToken cancellationToken) =>
        Ok(await _catalog.GetServicesAsync(id, cancellationToken));
}
