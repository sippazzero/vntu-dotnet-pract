using CarService.BLL.DTOs;
using MediatR;

namespace CarService.BLL.Requests;

public sealed record GetWorkOrdersQuery(
    WorkOrderQuery Query,
    bool ForCurrentUser = false) : IRequest<PagedResult<WorkOrderListItemDto>>;

public sealed record GetWorkOrderByIdQuery(int Id)
    : IRequest<WorkOrderDetailsDto>;

public sealed record CreateWorkOrderCommand(CreateWorkOrderDto Request)
    : IRequest<WorkOrderDetailsDto>;

public sealed record AddWorkOrderLineCommand(
    int WorkOrderId,
    SaveWorkOrderLineDto Request) : IRequest<WorkOrderLineDto>;

public sealed record UpdateWorkOrderLineCommand(
    int WorkOrderId,
    int LineId,
    UpdateWorkOrderLineDto Request) : IRequest;

public sealed record RemoveWorkOrderLineCommand(
    int WorkOrderId,
    int LineId) : IRequest;

public sealed record StartWorkOrderCommand(int Id) : IRequest;

public sealed record CompleteWorkOrderCommand(int Id) : IRequest;

public sealed record PayWorkOrderCommand(int Id) : IRequest;

public sealed record CancelWorkOrderCommand(int Id) : IRequest;
