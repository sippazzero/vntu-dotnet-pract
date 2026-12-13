using CarService.BLL.Authentication;
using CarService.BLL.DTOs;
using CarService.BLL.Errors;
using CarService.BLL.Extensions;
using CarService.BLL.Requests;
using CarService.DAL.Data;
using CarService.DAL.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CarService.BLL.Handlers;

public sealed class GetMeHandler(
    AppDbContext db,
    ICurrentUser currentUser) : IRequestHandler<GetMeQuery, MeDto>
{
    public async Task<MeDto> Handle(
        GetMeQuery request,
        CancellationToken cancellationToken)
    {
        User? user = await db.Users
            .Include(item => item.Role)
            .FirstOrDefaultAsync(
                item => item.Id == currentUser.UserId,
                cancellationToken)
            ?? throw new NotFoundException("Користувач", currentUser.UserId);

        Client? client = await db.Clients
            .FirstOrDefaultAsync(
                item => item.UserId == currentUser.UserId,
                cancellationToken);

        return new MeDto(
            user.Id,
            user.Email,
            user.Role.Name,
            client?.Id,
            client?.FullName);
    }
}

public sealed class GetUsersHandler(AppDbContext db)
    : IRequestHandler<GetUsersQuery, PagedResult<UserListItemDto>>
{
    public async Task<PagedResult<UserListItemDto>> Handle(
        GetUsersQuery request,
        CancellationToken cancellationToken) =>
        await db.Users
            .AsNoTracking()
            .OrderBy(user => user.Id)
            .Select(user => new UserListItemDto(
                user.Id,
                user.Email,
                user.Role.Name,
                user.IsActive,
                new DateTimeOffset(
                    DateTime.SpecifyKind(user.CreatedAt, DateTimeKind.Utc))))
            .ToPagedResultAsync(
                request.Query.Page,
                request.Query.PageSize,
                cancellationToken);
}

public sealed class ChangeUserRoleHandler(
    AppDbContext db,
    ICurrentUser currentUser) : IRequestHandler<ChangeUserRoleCommand>
{
    public async Task Handle(
        ChangeUserRoleCommand request,
        CancellationToken cancellationToken)
    {
        User? user = await db.Users.FindAsync(
            [request.Id],
            cancellationToken)
            ?? throw new NotFoundException("Користувач", request.Id);

        if (request.Id == currentUser.UserId &&
            request.Request.Role != RoleNames.Admin)
        {
            throw new ConflictException(
                "Не можна зняти роль Admin із себе.");
        }

        Role role = await db.Roles.FirstAsync(
            item => item.Name == request.Request.Role,
            cancellationToken);
        user.RoleId = role.Id;
        await db.SaveChangesAsync(cancellationToken);
    }
}

public sealed class GetClientsHandler(AppDbContext db)
    : IRequestHandler<GetClientsQuery, PagedResult<ClientListItemDto>>
{
    public async Task<PagedResult<ClientListItemDto>> Handle(
        GetClientsQuery request,
        CancellationToken cancellationToken) =>
        await db.Clients
            .AsNoTracking()
            .OrderBy(client => client.FullName)
            .ThenBy(client => client.Id)
            .Select(client => new ClientListItemDto(
                client.Id,
                client.FullName,
                client.Phone,
                client.User == null ? null : client.User.Email,
                client.WorkOrders.Count))
            .ToPagedResultAsync(
                request.Query.Page,
                request.Query.PageSize,
                cancellationToken);
}

public sealed class GetClientWorkOrdersHandler(
    AppDbContext db,
    IMediator mediator)
    : IRequestHandler<GetClientWorkOrdersQuery, PagedResult<WorkOrderListItemDto>>
{
    public async Task<PagedResult<WorkOrderListItemDto>> Handle(
        GetClientWorkOrdersQuery request,
        CancellationToken cancellationToken)
    {
        if (!await db.Clients.AnyAsync(
                client => client.Id == request.ClientId,
                cancellationToken))
        {
            throw new NotFoundException("Клієнт", request.ClientId);
        }

        return await mediator.Send(
            new GetWorkOrdersQuery(
                request.Query with { ClientId = request.ClientId }),
            cancellationToken);
    }
}
