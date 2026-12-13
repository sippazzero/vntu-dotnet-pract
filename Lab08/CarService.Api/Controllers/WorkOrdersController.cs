using CarService.Api.Auth;
using CarService.BLL.DTOs;
using CarService.BLL.Requests;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarService.Api.Controllers;

[ApiController]
[Route("api/work-orders")]
[Authorize]
public sealed class WorkOrdersController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<WorkOrderListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<WorkOrderListItemDto>>> GetAll(
        [FromQuery] WorkOrderQuery query,
        CancellationToken cancellationToken) =>
        Ok(await mediator.Send(
            new GetWorkOrdersQuery(query),
            cancellationToken));

    [HttpGet("{id:int}")]
    [ProducesResponseType<WorkOrderDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WorkOrderDetailsDto>> GetById(
        int id,
        CancellationToken cancellationToken) =>
        Ok(await mediator.Send(
            new GetWorkOrderByIdQuery(id),
            cancellationToken));

    [HttpPost]
    [ProducesResponseType<WorkOrderDetailsDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<WorkOrderDetailsDto>> Create(
        CreateWorkOrderDto request,
        CancellationToken cancellationToken)
    {
        WorkOrderDetailsDto workOrder = await mediator.Send(
            new CreateWorkOrderCommand(request),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = workOrder.Id }, workOrder);
    }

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
        WorkOrderLineDto line = await mediator.Send(
            new AddWorkOrderLineCommand(id, request),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, line);
    }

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
        await mediator.Send(
            new UpdateWorkOrderLineCommand(id, lineId, request),
            cancellationToken);
        return NoContent();
    }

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
        await mediator.Send(
            new RemoveWorkOrderLineCommand(id, lineId),
            cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:int}/start")]
    [Authorize(Policy = Policies.StaffOnly)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Start(
        int id,
        CancellationToken cancellationToken)
    {
        await mediator.Send(new StartWorkOrderCommand(id), cancellationToken);
        return NoContent();
    }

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
        await mediator.Send(new CompleteWorkOrderCommand(id), cancellationToken);
        return NoContent();
    }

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
        await mediator.Send(new PayWorkOrderCommand(id), cancellationToken);
        return NoContent();
    }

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
        await mediator.Send(new CancelWorkOrderCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpGet("/api/me/work-orders")]
    [ProducesResponseType<PagedResult<WorkOrderListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<WorkOrderListItemDto>>> GetMine(
        [FromQuery] WorkOrderQuery query,
        CancellationToken cancellationToken) =>
        Ok(await mediator.Send(
            new GetWorkOrdersQuery(query, ForCurrentUser: true),
            cancellationToken));
}
