using CarService.BLL.Authentication;
using CarService.BLL.DTOs;
using CarService.BLL.Errors;
using CarService.BLL.Extensions;
using CarService.BLL.Requests;
using CarService.DAL.Data;
using CarService.DAL.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using static CarService.BLL.Handlers.WorkOrderMapping;

namespace CarService.BLL.Handlers;

public sealed class GetWorkOrdersHandler(
    AppDbContext db,
    ICurrentUser currentUser)
    : IRequestHandler<GetWorkOrdersQuery, PagedResult<WorkOrderListItemDto>>
{
    public async Task<PagedResult<WorkOrderListItemDto>> Handle(
        GetWorkOrdersQuery request,
        CancellationToken cancellationToken)
    {
        WorkOrderQuery query = request.Query;
        IQueryable<WorkOrder> filtered = db.WorkOrders.AsNoTracking();

        if (IsCustomer(currentUser))
        {
            int? clientId = await FindCurrentClientIdAsync(cancellationToken);
            if (!clientId.HasValue)
            {
                if (request.ForCurrentUser)
                {
                    return EmptyPage(query);
                }

                throw new ForbiddenException(
                    "Обліковий запис не має профілю клієнта.");
            }

            filtered = filtered.Where(item => item.ClientId == clientId.Value);
        }
        else if (query.ClientId.HasValue)
        {
            filtered = filtered.Where(item => item.ClientId == query.ClientId.Value);
        }

        if (query.Status.HasValue)
        {
            filtered = filtered.Where(item => item.Status == query.Status.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.PlateNumber))
        {
            string plateNumber = NormalizePlateNumber(query.PlateNumber);
            filtered = filtered.Where(item => item.PlateNumber == plateNumber);
        }

        IOrderedQueryable<WorkOrder> ordered = query.Desc
            ? filtered.OrderByDescending(item => item.CreatedAt)
            : filtered.OrderBy(item => item.CreatedAt);

        return await ordered
            .ThenBy(item => item.Id)
            .Select(item => new WorkOrderListItemDto(
                item.Id,
                item.Client.FullName,
                item.CarModel,
                item.PlateNumber,
                item.Status,
                ToDateTimeOffset(item.CreatedAt),
                item.Lines.Count,
                item.Lines.Sum(line => line.Price)))
            .ToPagedResultAsync(
                query.Page,
                query.PageSize,
                cancellationToken);
    }

    private async Task<int?> FindCurrentClientIdAsync(
        CancellationToken cancellationToken) =>
        await db.Clients
            .Where(client => client.UserId == currentUser.UserId)
            .Select(client => (int?)client.Id)
            .FirstOrDefaultAsync(cancellationToken);

    private static PagedResult<WorkOrderListItemDto> EmptyPage(
        WorkOrderQuery query) =>
        new([], query.Page, query.PageSize, 0, 0);
}

public sealed class GetWorkOrderByIdHandler(
    AppDbContext db,
    ICurrentUser currentUser)
    : IRequestHandler<GetWorkOrderByIdQuery, WorkOrderDetailsDto>
{
    public async Task<WorkOrderDetailsDto> Handle(
        GetWorkOrderByIdQuery request,
        CancellationToken cancellationToken)
    {
        WorkOrderDetailsProjection? projection = await db.WorkOrders
            .AsNoTracking()
            .Where(item => item.Id == request.Id)
            .Select(item => new WorkOrderDetailsProjection(
                item.Id,
                item.ClientId,
                item.Client.FullName,
                item.CarModel,
                item.PlateNumber,
                item.Status,
                item.CreatedAt))
            .FirstOrDefaultAsync(cancellationToken);
        if (projection is null)
        {
            throw new NotFoundException("Замовлення на ремонт", request.Id);
        }

        await EnsureOwnerAsync(projection.ClientId, cancellationToken);

        IReadOnlyList<WorkOrderLineDto> lines = await db.WorkOrderLines
            .AsNoTracking()
            .Where(line => line.WorkOrderId == request.Id)
            .OrderBy(line => line.Id)
            .Select(line => new WorkOrderLineDto(
                line.Id,
                line.ServiceId,
                line.Service.Code,
                line.Service.Name,
                line.Price,
                line.Comment))
            .ToListAsync(cancellationToken);

        return new WorkOrderDetailsDto(
            projection.Id,
            projection.ClientId,
            projection.ClientName,
            projection.CarModel,
            projection.PlateNumber,
            projection.Status,
            ToDateTimeOffset(projection.CreatedAt),
            lines,
            lines.Sum(line => line.Price));
    }

    private async Task EnsureOwnerAsync(
        int clientId,
        CancellationToken cancellationToken)
    {
        if (!IsCustomer(currentUser))
        {
            return;
        }

        int? ownClientId = await db.Clients
            .Where(client => client.UserId == currentUser.UserId)
            .Select(client => (int?)client.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (!ownClientId.HasValue || ownClientId.Value != clientId)
        {
            throw new ForbiddenException(
                "Замовлення належить іншому клієнту.");
        }
    }
}

public sealed class CreateWorkOrderHandler(
    AppDbContext db,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<CreateWorkOrderCommand, WorkOrderDetailsDto>
{
    public async Task<WorkOrderDetailsDto> Handle(
        CreateWorkOrderCommand request,
        CancellationToken cancellationToken)
    {
        int? clientId;
        if (IsCustomer(currentUser))
        {
            clientId = await FindCurrentClientIdAsync(cancellationToken);
            if (!clientId.HasValue)
            {
                throw new ForbiddenException(
                    "Обліковий запис не має профілю клієнта.");
            }
        }
        else
        {
            clientId = request.Request.ClientId;
        }

        if (!clientId.HasValue)
        {
            throw new BusinessRuleException("Вкажіть клієнта.");
        }

        Client? client = await db.Clients
            .FirstOrDefaultAsync(
                item => item.Id == clientId.Value,
                cancellationToken);
        if (client is null)
        {
            throw new NotFoundException("Клієнт", clientId);
        }

        string plateNumber = NormalizePlateNumber(request.Request.PlateNumber);
        if (await db.WorkOrders.AnyAsync(
                item =>
                    item.PlateNumber == plateNumber &&
                    (item.Status == WorkOrderStatus.New ||
                     item.Status == WorkOrderStatus.InProgress),
                cancellationToken))
        {
            throw new ConflictException(
                $"Для держномера «{plateNumber}» уже є активне замовлення.");
        }

        WorkOrder workOrder = new()
        {
            ClientId = client.Id,
            Client = client,
            CarModel = request.Request.CarModel.Trim(),
            PlateNumber = plateNumber,
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime,
            Status = WorkOrderStatus.New
        };
        db.WorkOrders.Add(workOrder);
        await db.SaveChangesAsync(cancellationToken);

        return new WorkOrderDetailsDto(
            workOrder.Id,
            client.Id,
            client.FullName,
            workOrder.CarModel,
            workOrder.PlateNumber,
            workOrder.Status,
            ToDateTimeOffset(workOrder.CreatedAt),
            [],
            0);
    }

    private async Task<int?> FindCurrentClientIdAsync(
        CancellationToken cancellationToken) =>
        await db.Clients
            .Where(client => client.UserId == currentUser.UserId)
            .Select(client => (int?)client.Id)
            .FirstOrDefaultAsync(cancellationToken);
}

public sealed class AddWorkOrderLineHandler(AppDbContext db)
    : IRequestHandler<AddWorkOrderLineCommand, WorkOrderLineDto>
{
    public async Task<WorkOrderLineDto> Handle(
        AddWorkOrderLineCommand request,
        CancellationToken cancellationToken)
    {
        WorkOrder? workOrder = await db.WorkOrders
            .FirstOrDefaultAsync(
                item => item.Id == request.WorkOrderId,
                cancellationToken);
        if (workOrder is null)
        {
            throw new NotFoundException(
                "Замовлення на ремонт",
                request.WorkOrderId);
        }

        EnsureLinesEditable(workOrder);

        Service? service = await db.Services
            .FirstOrDefaultAsync(
                item => item.Id == request.Request.ServiceId,
                cancellationToken);
        if (service is null)
        {
            throw new NotFoundException("Послуга", request.Request.ServiceId);
        }

        if (await db.WorkOrderLines.AnyAsync(
                line =>
                    line.WorkOrderId == request.WorkOrderId &&
                    line.ServiceId == request.Request.ServiceId,
                cancellationToken))
        {
            throw new ConflictException(
                $"Послуга з id {request.Request.ServiceId} вже додана до цього замовлення.");
        }

        WorkOrderLine line = new()
        {
            WorkOrderId = workOrder.Id,
            WorkOrder = workOrder,
            ServiceId = service.Id,
            Service = service,
            Price = service.Price,
            Comment = NormalizeComment(request.Request.Comment)
        };
        db.WorkOrderLines.Add(line);
        await db.SaveChangesAsync(cancellationToken);

        return new WorkOrderLineDto(
            line.Id,
            service.Id,
            service.Code,
            service.Name,
            line.Price,
            line.Comment);
    }
}

public sealed class UpdateWorkOrderLineHandler(AppDbContext db)
    : IRequestHandler<UpdateWorkOrderLineCommand>
{
    public async Task Handle(
        UpdateWorkOrderLineCommand request,
        CancellationToken cancellationToken)
    {
        WorkOrder? workOrder = await db.WorkOrders
            .FirstOrDefaultAsync(
                item => item.Id == request.WorkOrderId,
                cancellationToken);
        if (workOrder is null)
        {
            throw new NotFoundException(
                "Замовлення на ремонт",
                request.WorkOrderId);
        }

        EnsureLinesEditable(workOrder);
        WorkOrderLine? line = await db.WorkOrderLines
            .FirstOrDefaultAsync(
                item =>
                    item.Id == request.LineId &&
                    item.WorkOrderId == request.WorkOrderId,
                cancellationToken);
        if (line is null)
        {
            throw new NotFoundException("Робота у замовленні", request.LineId);
        }

        line.Comment = NormalizeComment(request.Request.Comment);
        await db.SaveChangesAsync(cancellationToken);
    }
}

public sealed class RemoveWorkOrderLineHandler(AppDbContext db)
    : IRequestHandler<RemoveWorkOrderLineCommand>
{
    public async Task Handle(
        RemoveWorkOrderLineCommand request,
        CancellationToken cancellationToken)
    {
        WorkOrder? workOrder = await db.WorkOrders
            .FirstOrDefaultAsync(
                item => item.Id == request.WorkOrderId,
                cancellationToken);
        if (workOrder is null)
        {
            throw new NotFoundException(
                "Замовлення на ремонт",
                request.WorkOrderId);
        }

        EnsureLinesEditable(workOrder);
        WorkOrderLine? line = await db.WorkOrderLines
            .FirstOrDefaultAsync(
                item =>
                    item.Id == request.LineId &&
                    item.WorkOrderId == request.WorkOrderId,
                cancellationToken);
        if (line is null)
        {
            throw new NotFoundException("Робота у замовленні", request.LineId);
        }

        db.WorkOrderLines.Remove(line);
        await db.SaveChangesAsync(cancellationToken);
    }
}

public sealed class StartWorkOrderHandler(AppDbContext db)
    : IRequestHandler<StartWorkOrderCommand>
{
    public async Task Handle(
        StartWorkOrderCommand request,
        CancellationToken cancellationToken)
    {
        WorkOrder? workOrder = await db.WorkOrders
            .FirstOrDefaultAsync(item => item.Id == request.Id, cancellationToken);
        if (workOrder is null)
        {
            throw new NotFoundException("Замовлення на ремонт", request.Id);
        }

        if (workOrder.Status != WorkOrderStatus.New)
        {
            throw new ConflictException(
                "Розпочати можна лише нове замовлення.");
        }

        if (!await db.WorkOrderLines.AnyAsync(
                line => line.WorkOrderId == request.Id,
                cancellationToken))
        {
            throw new BusinessRuleException(
                "Не можна розпочати порожнє замовлення.");
        }

        workOrder.Status = WorkOrderStatus.InProgress;
        await db.SaveChangesAsync(cancellationToken);
    }
}

public sealed class CompleteWorkOrderHandler(AppDbContext db)
    : IRequestHandler<CompleteWorkOrderCommand>
{
    public async Task Handle(
        CompleteWorkOrderCommand request,
        CancellationToken cancellationToken) =>
        await ChangeStatusAsync(
            db,
            request.Id,
            WorkOrderStatus.InProgress,
            WorkOrderStatus.Done,
            "Завершити можна лише розпочате замовлення.",
            cancellationToken);
}

public sealed class PayWorkOrderHandler(AppDbContext db)
    : IRequestHandler<PayWorkOrderCommand>
{
    public async Task Handle(
        PayWorkOrderCommand request,
        CancellationToken cancellationToken) =>
        await ChangeStatusAsync(
            db,
            request.Id,
            WorkOrderStatus.Done,
            WorkOrderStatus.Paid,
            "Оплатити можна лише завершене замовлення.",
            cancellationToken);
}

public sealed class CancelWorkOrderHandler(
    AppDbContext db,
    ICurrentUser currentUser)
    : IRequestHandler<CancelWorkOrderCommand>
{
    public async Task Handle(
        CancelWorkOrderCommand request,
        CancellationToken cancellationToken)
    {
        WorkOrder? workOrder = await db.WorkOrders
            .FirstOrDefaultAsync(item => item.Id == request.Id, cancellationToken);
        if (workOrder is null)
        {
            throw new NotFoundException("Замовлення на ремонт", request.Id);
        }

        await EnsureOwnerAsync(workOrder.ClientId, cancellationToken);
        if (workOrder.Status is not (
            WorkOrderStatus.New or WorkOrderStatus.InProgress))
        {
            throw new ConflictException(
                "Скасувати можна лише нове або розпочате замовлення.");
        }

        workOrder.Status = WorkOrderStatus.Cancelled;
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureOwnerAsync(
        int clientId,
        CancellationToken cancellationToken)
    {
        if (!IsCustomer(currentUser))
        {
            return;
        }

        int? ownClientId = await db.Clients
            .Where(client => client.UserId == currentUser.UserId)
            .Select(client => (int?)client.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (!ownClientId.HasValue || ownClientId.Value != clientId)
        {
            throw new ForbiddenException(
                "Замовлення належить іншому клієнту.");
        }
    }
}

internal static class WorkOrderMapping
{
    public static bool IsCustomer(ICurrentUser currentUser) =>
        currentUser.Role == RoleNames.Customer;

    public static DateTimeOffset ToDateTimeOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    public static string NormalizePlateNumber(string plateNumber) =>
        plateNumber.Trim().ToUpperInvariant();

    public static string? NormalizeComment(string? comment) =>
        string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();

    public static void EnsureLinesEditable(WorkOrder workOrder)
    {
        if (workOrder.Status is not (
            WorkOrderStatus.New or WorkOrderStatus.InProgress))
        {
            throw new ConflictException(
                "Роботи можна змінювати лише в статусах New та InProgress.");
        }
    }

    public static async Task ChangeStatusAsync(
        AppDbContext db,
        int id,
        WorkOrderStatus expected,
        WorkOrderStatus next,
        string conflictMessage,
        CancellationToken cancellationToken)
    {
        WorkOrder? workOrder = await db.WorkOrders
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (workOrder is null)
        {
            throw new NotFoundException("Замовлення на ремонт", id);
        }

        if (workOrder.Status != expected)
        {
            throw new ConflictException(conflictMessage);
        }

        workOrder.Status = next;
        await db.SaveChangesAsync(cancellationToken);
    }
}

internal sealed record WorkOrderDetailsProjection(
    int Id,
    int ClientId,
    string ClientName,
    string CarModel,
    string PlateNumber,
    WorkOrderStatus Status,
    DateTime CreatedAt);
