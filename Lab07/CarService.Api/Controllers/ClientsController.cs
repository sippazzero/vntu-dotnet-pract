using CarService.Api.Auth;
using CarService.Api.DTOs;
using CarService.Api.Errors;
using CarService.Api.Services;
using CarService.DAL.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarService.Api.Controllers;

/// <summary>Повертає профілі клієнтів для Staff та Admin.</summary>
[ApiController]
[Route("api/clients")]
[Authorize(Policy = Policies.StaffOnly)]
public sealed class ClientsController(
    AppDbContext db,
    IWorkOrderCatalog workOrders) : ControllerBase
{
    /// <summary>Повертає сторінку клієнтів.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<ClientListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<ClientListItemDto>>> GetAll(
        [FromQuery] PageQuery query,
        CancellationToken cancellationToken)
    {
        int totalCount = await db.Clients.CountAsync(cancellationToken);
        IReadOnlyList<ClientListItemProjection> projections = await db.Clients
            .AsNoTracking()
            .OrderBy(client => client.FullName)
            .ThenBy(client => client.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(client => new ClientListItemProjection(
                client.Id,
                client.FullName,
                client.Phone,
                client.User == null ? null : client.User.Email,
                client.WorkOrders.Count))
            .ToListAsync(cancellationToken);

        IReadOnlyList<ClientListItemDto> items = projections
            .Select(item => new ClientListItemDto(
                item.Id,
                item.FullName,
                item.Phone,
                item.Email,
                item.WorkOrdersCount))
            .ToList();
        int totalPages =
            (int)Math.Ceiling(totalCount / (double)query.PageSize);
        return new PagedResult<ClientListItemDto>(
            items,
            query.Page,
            query.PageSize,
            totalCount,
            totalPages);
    }

    /// <summary>Повертає замовлення обраного клієнта.</summary>
    [HttpGet("{id:int}/work-orders")]
    [ProducesResponseType<PagedResult<WorkOrderListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<WorkOrderListItemDto>>> GetWorkOrders(
        int id,
        [FromQuery] WorkOrderQuery query,
        CancellationToken cancellationToken)
    {
        if (!await db.Clients.AnyAsync(
                client => client.Id == id,
                cancellationToken))
        {
            throw new NotFoundException("Клієнт", id);
        }

        return await workOrders.GetAllAsync(
            query with { ClientId = id },
            cancellationToken);
    }

    private sealed record ClientListItemProjection(
        int Id,
        string FullName,
        string Phone,
        string? Email,
        int WorkOrdersCount);
}
