using CarService.Api.Auth;
using CarService.Api.DTOs;
using CarService.Api.Errors;
using CarService.DAL.Data;
using CarService.DAL.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarService.Api.Controllers;

/// <summary>Керує користувачами та їхніми ролями.</summary>
[ApiController]
[Route("api/users")]
[Authorize(Policy = Policies.AdminOnly)]
public sealed class UsersController(AppDbContext db) : ControllerBase
{
    /// <summary>Повертає сторінку користувачів.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<UserListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<UserListItemDto>>> GetAll(
        [FromQuery] PageQuery query,
        CancellationToken cancellationToken)
    {
        int totalCount = await db.Users.CountAsync(cancellationToken);
        IReadOnlyList<UserListItemProjection> projections = await db.Users
            .AsNoTracking()
            .OrderBy(user => user.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(user => new UserListItemProjection(
                user.Id,
                user.Email,
                user.Role.Name,
                user.IsActive,
                user.CreatedAt))
            .ToListAsync(cancellationToken);

        IReadOnlyList<UserListItemDto> items = projections
            .Select(item => new UserListItemDto(
                item.Id,
                item.Email,
                item.Role,
                item.IsActive,
                new DateTimeOffset(
                    DateTime.SpecifyKind(item.CreatedAt, DateTimeKind.Utc))))
            .ToList();
        int totalPages =
            (int)Math.Ceiling(totalCount / (double)query.PageSize);
        return new PagedResult<UserListItemDto>(
            items,
            query.Page,
            query.PageSize,
            totalCount,
            totalPages);
    }

    /// <summary>Змінює роль користувача.</summary>
    [HttpPut("{id:int}/role")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ChangeRole(
        int id,
        ChangeRoleDto request,
        CancellationToken cancellationToken)
    {
        User? user = await db.Users.FindAsync([id], cancellationToken)
            ?? throw new NotFoundException("Користувач", id);

        if (id == User.GetUserId() && request.Role != RoleNames.Admin)
        {
            throw new ConflictException(
                "Не можна зняти роль Admin із себе.");
        }

        Role role = await db.Roles.FirstAsync(
            item => item.Name == request.Role,
            cancellationToken);
        user.RoleId = role.Id;
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private sealed record UserListItemProjection(
        int Id,
        string Email,
        string Role,
        bool IsActive,
        DateTime CreatedAt);
}
