using CarService.Api.DTOs;
using CarService.Api.Errors;
using CarService.DAL.Data;
using CarService.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace CarService.Api.Services;

public sealed class WorkOrderCatalog : IWorkOrderCatalog
{
    private readonly AppDbContext _db;

    public WorkOrderCatalog(AppDbContext db) => _db = db;

    public async Task<PagedResult<WorkOrderListItemDto>> GetAllAsync(
        WorkOrderQuery query,
        CancellationToken cancellationToken)
    {
        IQueryable<WorkOrder> filtered = _db.WorkOrders.AsNoTracking();

        if (query.ClientId.HasValue)
        {
            filtered = filtered.Where(
                item => item.ClientId == query.ClientId.Value);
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

        int totalCount = await filtered.CountAsync(cancellationToken);
        IOrderedQueryable<WorkOrder> ordered = query.Desc
            ? filtered.OrderByDescending(item => item.CreatedAt)
            : filtered.OrderBy(item => item.CreatedAt);
        ordered = ordered.ThenBy(item => item.Id);

        IReadOnlyList<WorkOrderListItemProjection> projections = await ordered
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(item => new WorkOrderListItemProjection(
                item.Id,
                item.Client.FullName,
                item.CarModel,
                item.PlateNumber,
                item.Status,
                item.CreatedAt,
                item.Lines.Count,
                item.Lines.Sum(line => line.Price)))
            .ToListAsync(cancellationToken);

        IReadOnlyList<WorkOrderListItemDto> items = projections
            .Select(ToListItemDto)
            .ToList();
        int totalPages = (int)Math.Ceiling(totalCount / (double)query.PageSize);
        return new PagedResult<WorkOrderListItemDto>(
            items,
            query.Page,
            query.PageSize,
            totalCount,
            totalPages);
    }

    public async Task<WorkOrderDetailsDto> GetByIdAsync(
        int id,
        CancellationToken cancellationToken)
    {
        WorkOrderDetailsProjection? projection = await _db.WorkOrders
            .AsNoTracking()
            .Where(item => item.Id == id)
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
            throw new NotFoundException("Замовлення на ремонт", id);
        }

        IReadOnlyList<WorkOrderLineDto> lines = await _db.WorkOrderLines
            .AsNoTracking()
            .Where(line => line.WorkOrderId == id)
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

    public async Task<WorkOrderDetailsDto> CreateAsync(
        CreateWorkOrderDto request,
        CancellationToken cancellationToken)
    {
        if (!request.ClientId.HasValue)
        {
            throw new BusinessRuleException("Вкажіть клієнта.");
        }

        Client? client = await _db.Clients
            .FirstOrDefaultAsync(
                item => item.Id == request.ClientId.Value,
                cancellationToken);
        if (client is null)
        {
            throw new NotFoundException("Клієнт", request.ClientId);
        }

        WorkOrder workOrder = new()
        {
            ClientId = client.Id,
            Client = client,
            CarModel = request.CarModel.Trim(),
            PlateNumber = NormalizePlateNumber(request.PlateNumber),
            CreatedAt = DateTime.UtcNow,
            Status = WorkOrderStatus.New
        };
        _db.WorkOrders.Add(workOrder);
        await _db.SaveChangesAsync(cancellationToken);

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

    public async Task<WorkOrderLineDto> AddLineAsync(
        int workOrderId,
        SaveWorkOrderLineDto request,
        CancellationToken cancellationToken)
    {
        WorkOrder? workOrder = await _db.WorkOrders
            .FirstOrDefaultAsync(item => item.Id == workOrderId, cancellationToken);
        if (workOrder is null)
        {
            throw new NotFoundException("Замовлення на ремонт", workOrderId);
        }

        EnsureLinesEditable(workOrder);

        Service? service = await _db.Services
            .FirstOrDefaultAsync(item => item.Id == request.ServiceId, cancellationToken);
        if (service is null)
        {
            throw new NotFoundException("Послуга", request.ServiceId);
        }

        if (await _db.WorkOrderLines.AnyAsync(
                line => line.WorkOrderId == workOrderId &&
                    line.ServiceId == request.ServiceId,
                cancellationToken))
        {
            throw new ConflictException(
                $"Послуга з id {request.ServiceId} вже додана до цього замовлення.");
        }

        WorkOrderLine line = new()
        {
            WorkOrderId = workOrder.Id,
            WorkOrder = workOrder,
            ServiceId = service.Id,
            Service = service,
            Price = service.Price,
            Comment = NormalizeComment(request.Comment)
        };
        _db.WorkOrderLines.Add(line);
        await _db.SaveChangesAsync(cancellationToken);

        return new WorkOrderLineDto(
            line.Id,
            service.Id,
            service.Code,
            service.Name,
            line.Price,
            line.Comment);
    }

    public async Task UpdateLineAsync(
        int workOrderId,
        int lineId,
        UpdateWorkOrderLineDto request,
        CancellationToken cancellationToken)
    {
        WorkOrder? workOrder = await _db.WorkOrders
            .FirstOrDefaultAsync(item => item.Id == workOrderId, cancellationToken);
        if (workOrder is null)
        {
            throw new NotFoundException("Замовлення на ремонт", workOrderId);
        }

        EnsureLinesEditable(workOrder);

        WorkOrderLine? line = await _db.WorkOrderLines
            .FirstOrDefaultAsync(
                item => item.Id == lineId && item.WorkOrderId == workOrderId,
                cancellationToken);
        if (line is null)
        {
            throw new NotFoundException("Робота у замовленні", lineId);
        }

        line.Comment = NormalizeComment(request.Comment);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteLineAsync(
        int workOrderId,
        int lineId,
        CancellationToken cancellationToken)
    {
        WorkOrder? workOrder = await _db.WorkOrders
            .FirstOrDefaultAsync(item => item.Id == workOrderId, cancellationToken);
        if (workOrder is null)
        {
            throw new NotFoundException("Замовлення на ремонт", workOrderId);
        }

        EnsureLinesEditable(workOrder);

        WorkOrderLine? line = await _db.WorkOrderLines
            .FirstOrDefaultAsync(
                item => item.Id == lineId && item.WorkOrderId == workOrderId,
                cancellationToken);
        if (line is null)
        {
            throw new NotFoundException("Робота у замовленні", lineId);
        }

        _db.WorkOrderLines.Remove(line);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task StartAsync(int id, CancellationToken cancellationToken) =>
        ChangeStatusAsync(
            id,
            WorkOrderStatus.New,
            WorkOrderStatus.InProgress,
            "Розпочати можна лише нове замовлення.",
            cancellationToken);

    public Task CompleteAsync(int id, CancellationToken cancellationToken) =>
        ChangeStatusAsync(
            id,
            WorkOrderStatus.InProgress,
            WorkOrderStatus.Done,
            "Завершити можна лише розпочате замовлення.",
            cancellationToken);

    public Task PayAsync(int id, CancellationToken cancellationToken) =>
        ChangeStatusAsync(
            id,
            WorkOrderStatus.Done,
            WorkOrderStatus.Paid,
            "Оплатити можна лише завершене замовлення.",
            cancellationToken);

    public async Task CancelAsync(int id, CancellationToken cancellationToken)
    {
        WorkOrder? workOrder = await _db.WorkOrders
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (workOrder is null)
        {
            throw new NotFoundException("Замовлення на ремонт", id);
        }

        if (workOrder.Status is not (WorkOrderStatus.New or WorkOrderStatus.InProgress))
        {
            throw new ConflictException(
                "Скасувати можна лише нове або розпочате замовлення.");
        }

        workOrder.Status = WorkOrderStatus.Cancelled;
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task ChangeStatusAsync(
        int id,
        WorkOrderStatus expected,
        WorkOrderStatus next,
        string conflictMessage,
        CancellationToken cancellationToken)
    {
        WorkOrder? workOrder = await _db.WorkOrders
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
        await _db.SaveChangesAsync(cancellationToken);
    }

    private static void EnsureLinesEditable(WorkOrder workOrder)
    {
        if (workOrder.Status is not (
            WorkOrderStatus.New or WorkOrderStatus.InProgress))
        {
            throw new ConflictException(
                "Роботи можна змінювати лише в статусах New та InProgress.");
        }
    }

    private static WorkOrderListItemDto ToListItemDto(
        WorkOrderListItemProjection projection) =>
        new(
            projection.Id,
            projection.ClientName,
            projection.CarModel,
            projection.PlateNumber,
            projection.Status,
            ToDateTimeOffset(projection.CreatedAt),
            projection.LineCount,
            projection.Total);

    private static DateTimeOffset ToDateTimeOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private static string NormalizePlateNumber(string plateNumber) =>
        plateNumber.Trim().ToUpperInvariant();

    private static string? NormalizeComment(string? comment) =>
        string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();

    private sealed record WorkOrderListItemProjection(
        int Id,
        string ClientName,
        string CarModel,
        string PlateNumber,
        WorkOrderStatus Status,
        DateTime CreatedAt,
        int LineCount,
        decimal Total);

    private sealed record WorkOrderDetailsProjection(
        int Id,
        int ClientId,
        string ClientName,
        string CarModel,
        string PlateNumber,
        WorkOrderStatus Status,
        DateTime CreatedAt);
}
