using CarService.Api.Auth;
using CarService.BLL.DTOs;
using CarService.BLL.Requests;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarService.Api.Controllers;

[ApiController]
[Route("api/clients")]
[Authorize(Policy = Policies.StaffOnly)]
public sealed class ClientsController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<ClientListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<ClientListItemDto>>> GetAll(
        [FromQuery] PageQuery query,
        CancellationToken cancellationToken) =>
        Ok(await mediator.Send(
            new GetClientsQuery(query),
            cancellationToken));

    [HttpGet("{id:int}/work-orders")]
    [ProducesResponseType<PagedResult<WorkOrderListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<WorkOrderListItemDto>>> GetWorkOrders(
        int id,
        [FromQuery] WorkOrderQuery query,
        CancellationToken cancellationToken) =>
        Ok(await mediator.Send(
            new GetClientWorkOrdersQuery(id, query),
            cancellationToken));
}
