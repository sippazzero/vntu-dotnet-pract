using CarService.Api.Auth;
using CarService.BLL.DTOs;
using CarService.BLL.Requests;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarService.Api.Controllers;

[ApiController]
[Route("api/service-categories")]
[Authorize(Policy = Policies.AdminOnly)]
public sealed class ServiceCategoriesController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<IReadOnlyList<ServiceCategoryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ServiceCategoryDto>>> GetAll(
        CancellationToken cancellationToken) =>
        Ok(await mediator.Send(
            new GetServiceCategoriesQuery(),
            cancellationToken));

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType<ServiceCategoryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServiceCategoryDto>> GetById(
        int id,
        CancellationToken cancellationToken) =>
        Ok(await mediator.Send(
            new GetServiceCategoryByIdQuery(id),
            cancellationToken));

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
        ServiceCategoryDto category = await mediator.Send(
            new CreateServiceCategoryCommand(request),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = category.Id }, category);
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
        SaveServiceCategoryDto request,
        CancellationToken cancellationToken)
    {
        await mediator.Send(
            new UpdateServiceCategoryCommand(id, request),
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
            new DeleteServiceCategoryCommand(id),
            cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:int}/services")]
    [AllowAnonymous]
    [ProducesResponseType<IReadOnlyList<ServiceDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ServiceDto>>> GetServices(
        int id,
        CancellationToken cancellationToken) =>
        Ok(await mediator.Send(
            new GetCategoryServicesQuery(id),
            cancellationToken));
}
