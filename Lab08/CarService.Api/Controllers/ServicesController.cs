using CarService.Api.Auth;
using CarService.BLL.DTOs;
using CarService.BLL.Requests;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarService.Api.Controllers;

[ApiController]
[Route("api/services")]
[Authorize(Policy = Policies.AdminOnly)]
public sealed class ServicesController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<PagedResult<ServiceListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<ServiceListItemDto>>> GetAll(
        [FromQuery] ServiceQuery query,
        CancellationToken cancellationToken) =>
        Ok(await mediator.Send(
            new GetServicesQuery(query),
            cancellationToken));

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType<ServiceDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServiceDetailsDto>> GetById(
        int id,
        CancellationToken cancellationToken) =>
        Ok(await mediator.Send(
            new GetServiceByIdQuery(id),
            cancellationToken));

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
        ServiceDetailsDto service = await mediator.Send(
            new CreateServiceCommand(request),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = service.Id }, service);
    }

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
        await mediator.Send(
            new UpdateServiceCommand(id, request),
            cancellationToken);
        return NoContent();
    }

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
        await mediator.Send(
            new DeleteServiceCommand(id),
            cancellationToken);
        return NoContent();
    }
}
