using CarService.Api.Auth;
using CarService.Api.DTOs;
using CarService.Api.Errors;
using CarService.Api.Services;
using CarService.DAL.Data;
using CarService.DAL.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarService.Api.Controllers;

/// <summary>Керує замовленнями на ремонт та їхніми роботами.</summary>
[ApiController]
[Route("api/work-orders")]
[Authorize]
public sealed class WorkOrdersController : ControllerBase
{
    private readonly IWorkOrderCatalog _catalog;
    private readonly AppDbContext _db;

    public WorkOrdersController(
        IWorkOrderCatalog catalog,
        AppDbContext db)
    {
        _catalog = catalog;
        _db = db;
    }

    /// <summary>Повертає сторінку замовлень із фільтрами та сортуванням.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<WorkOrderListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<WorkOrderListItemDto>>> GetAll(
        [FromQuery] WorkOrderQuery query,
        CancellationToken cancellationToken)
    {
        int? ownClientId = await GetOwnClientIdAsync(cancellationToken);
        return Ok(await _catalog.GetAllAsync(
            query with { ClientId = ownClientId ?? query.ClientId },
            cancellationToken));
    }

    /// <summary>Повертає деталі замовлення з роботами та сумою.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<WorkOrderDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WorkOrderDetailsDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        WorkOrderDetailsDto workOrder =
            await _catalog.GetByIdAsync(id, cancellationToken);
        await EnsureOwnerAsync(workOrder.ClientId, cancellationToken);
        return Ok(workOrder);
    }

    /// <summary>Створює замовлення на ремонт у статусі New.</summary>
    [HttpPost]
    [ProducesResponseType<WorkOrderDetailsDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WorkOrderDetailsDto>> Create(
        CreateWorkOrderDto request,
        CancellationToken cancellationToken)
    {
        int? ownClientId = await GetOwnClientIdAsync(cancellationToken);
        int? clientId = ownClientId ?? request.ClientId;
        if (!clientId.HasValue)
        {
            ModelState.AddModelError(
                nameof(request.ClientId),
                "Вкажіть клієнта.");
            return ValidationProblem();
        }

        WorkOrderDetailsDto workOrder =
            await _catalog.CreateAsync(
                request with { ClientId = clientId },
                cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = workOrder.Id }, workOrder);
    }

    /// <summary>Додає роботу до замовлення.</summary>
    [HttpPost("{id:int}/services")]
    [Authorize(Policy = Policies.StaffOnly)]
    [ProducesResponseType<WorkOrderLineDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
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
    [Authorize(Policy = Policies.StaffOnly)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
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
    [Authorize(Policy = Policies.StaffOnly)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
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
    [Authorize(Policy = Policies.StaffOnly)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Start(
        int id,
        CancellationToken cancellationToken)
    {
        await _catalog.StartAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Переводить замовлення зі статусу InProgress до Done.</summary>
    [HttpPost("{id:int}/complete")]
    [Authorize(Policy = Policies.StaffOnly)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Complete(
        int id,
        CancellationToken cancellationToken)
    {
        await _catalog.CompleteAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Переводить замовлення зі статусу Done до Paid.</summary>
    [HttpPost("{id:int}/pay")]
    [Authorize(Policy = Policies.StaffOnly)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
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
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Cancel(
        int id,
        CancellationToken cancellationToken)
    {
        await FindWorkOrderAsync(id, cancellationToken);
        await _catalog.CancelAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Повертає замовлення поточного користувача.</summary>
    [HttpGet("/api/me/work-orders")]
    [ProducesResponseType<PagedResult<WorkOrderListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<WorkOrderListItemDto>>> GetMine(
        [FromQuery] WorkOrderQuery query,
        CancellationToken cancellationToken)
    {
        int? clientId = await FindCurrentClientIdAsync(cancellationToken);
        if (!clientId.HasValue)
        {
            return new PagedResult<WorkOrderListItemDto>(
                [],
                query.Page,
                query.PageSize,
                0,
                0);
        }

        return Ok(await _catalog.GetAllAsync(
            query with { ClientId = clientId },
            cancellationToken));
    }

    private async Task<int?> FindCurrentClientIdAsync(
        CancellationToken cancellationToken)
    {
        int userId = User.GetUserId();
        return await _db.Clients
            .Where(client => client.UserId == userId)
            .Select(client => (int?)client.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<int?> GetOwnClientIdAsync(
        CancellationToken cancellationToken)
    {
        if (User.IsStaff())
        {
            return null;
        }

        return await FindCurrentClientIdAsync(cancellationToken)
            ?? throw new ForbiddenException(
                "Обліковий запис не має профілю клієнта.");
    }

    private async Task EnsureOwnerAsync(
        int clientId,
        CancellationToken cancellationToken)
    {
        int? ownClientId = await GetOwnClientIdAsync(cancellationToken);
        if (ownClientId.HasValue && ownClientId.Value != clientId)
        {
            throw new ForbiddenException(
                "Замовлення належить іншому клієнту.");
        }
    }

    private async Task<WorkOrder> FindWorkOrderAsync(
        int id,
        CancellationToken cancellationToken)
    {
        WorkOrder workOrder = await _db.WorkOrders.FindAsync(
            [id],
            cancellationToken)
            ?? throw new NotFoundException("Замовлення на ремонт", id);
        await EnsureOwnerAsync(workOrder.ClientId, cancellationToken);
        return workOrder;
    }
}
