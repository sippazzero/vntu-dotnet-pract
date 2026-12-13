using CarService.Api.Auth;
using CarService.Api.DTOs;
using CarService.Api.Errors;
using CarService.DAL.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarService.Api.Controllers;

/// <summary>Повертає дані поточного користувача.</summary>
[ApiController]
[Route("api/me")]
[Authorize]
public sealed class MeController(AppDbContext db) : ControllerBase
{
    /// <summary>Повертає поточного користувача та профіль клієнта.</summary>
    [HttpGet]
    [ProducesResponseType<MeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<MeDto>> Get(
        CancellationToken cancellationToken)
    {
        int userId = User.GetUserId();
        var user = await db.Users
            .Include(item => item.Role)
            .FirstOrDefaultAsync(
                item => item.Id == userId,
                cancellationToken)
            ?? throw new NotFoundException("Користувач", userId);
        var client = await db.Clients
            .FirstOrDefaultAsync(
                item => item.UserId == userId,
                cancellationToken);

        return new MeDto(
            user.Id,
            user.Email,
            user.Role.Name,
            client?.Id,
            client?.FullName);
    }
}
