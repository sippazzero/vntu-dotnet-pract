using CarService.Api.DTOs;
using CarService.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace CarService.Api.Controllers;

/// <summary>Керує замовленнями на ремонт та їхніми роботами.</summary>
[ApiController]
[Route("api/work-orders")]
public sealed class WorkOrdersController : ControllerBase
{
    private readonly IWorkOrderCatalog _catalog;

    public WorkOrdersController(IWorkOrderCatalog catalog) => _catalog = catalog;

    /// <summary>Повертає сторінку замовлень із фільтрами та сортуванням.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<WorkOrderListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<WorkOrderListItemDto>>> GetAll(
        [FromQuery] WorkOrderQuery query,
        CancellationToken cancellationToken) =>
        Ok(await _catalog.GetAllAsync(query, cancellationToken));

    /// <summary>Повертає деталі замовлення з роботами та сумою.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<WorkOrderDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WorkOrderDetailsDto>> GetById(
        int id,
        CancellationToken cancellationToken) =>
        Ok(await _catalog.GetByIdAsync(id, cancellationToken));

    /// <summary>Створює замовлення на ремонт у статусі New.</summary>
    [HttpPost]
    [ProducesResponseType<WorkOrderDetailsDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WorkOrderDetailsDto>> Create(
        CreateWorkOrderDto request,
        CancellationToken cancellationToken)
    {
        WorkOrderDetailsDto workOrder =
            await _catalog.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = workOrder.Id }, workOrder);
    }

    /// <summary>Додає роботу до замовлення.</summary>
    [HttpPost("{id:int}/services")]
    [ProducesResponseType<WorkOrderLineDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<WorkOrderLineDto>> AddLine(
        int id,
        SaveWorkOrderLineDto request,
        CancellationToken cancellationToken)
    {
        WorkOrderLineDto line =
            await _catalog.AddLineAsync(id, request, cancellationToken);
        return CreatedAtAction(
            nameof(GetById),
            new { id },
            line);
    }

    /// <summary>Змінює коментар до роботи у замовленні.</summary>
    [HttpPut("{id:int}/services/{lineId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateLine(
        int id,
        int lineId,
        UpdateWorkOrderLineDto request,
        CancellationToken cancellationToken)
    {
        await _catalog.UpdateLineAsync(id, lineId, request, cancellationToken);
        return NoContent();
    }

    /// <summary>Видаляє роботу з замовлення.</summary>
    [HttpDelete("{id:int}/services/{lineId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteLine(
        int id,
        int lineId,
        CancellationToken cancellationToken)
    {
        await _catalog.DeleteLineAsync(id, lineId, cancellationToken);
        return NoContent();
    }

    /// <summary>Переводить замовлення зі статусу New до InProgress.</summary>
    [HttpPost("{id:int}/start")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Start(
        int id,
        CancellationToken cancellationToken)
    {
        await _catalog.StartAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Переводить замовлення зі статусу InProgress до Done.</summary>
    [HttpPost("{id:int}/complete")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Complete(
        int id,
        CancellationToken cancellationToken)
    {
        await _catalog.CompleteAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Переводить замовлення зі статусу Done до Paid.</summary>
    [HttpPost("{id:int}/pay")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Pay(
        int id,
        CancellationToken cancellationToken)
    {
        await _catalog.PayAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Скасовує нове або розпочате замовлення.</summary>
    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(
        int id,
        CancellationToken cancellationToken)
    {
        await _catalog.CancelAsync(id, cancellationToken);
        return NoContent();
    }
}
