using CarService.BLL.DTOs;
using MediatR;

namespace CarService.BLL.Requests;

public sealed record GetMeQuery : IRequest<MeDto>;

public sealed record GetUsersQuery(PageQuery Query)
    : IRequest<PagedResult<UserListItemDto>>;

public sealed record ChangeUserRoleCommand(
    int Id,
    ChangeRoleDto Request) : IRequest;

public sealed record GetClientsQuery(PageQuery Query)
    : IRequest<PagedResult<ClientListItemDto>>;

public sealed record GetClientWorkOrdersQuery(
    int ClientId,
    WorkOrderQuery Query) : IRequest<PagedResult<WorkOrderListItemDto>>;
