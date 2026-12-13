using CarService.Api.DTOs;

namespace CarService.Api.Services;

public interface IWorkOrderCatalog
{
    Task<PagedResult<WorkOrderListItemDto>> GetAllAsync(
        WorkOrderQuery query,
        CancellationToken cancellationToken);
    Task<WorkOrderDetailsDto> GetByIdAsync(
        int id,
        CancellationToken cancellationToken);
    Task<WorkOrderDetailsDto> CreateAsync(
        CreateWorkOrderDto request,
        CancellationToken cancellationToken);
    Task<WorkOrderLineDto> AddLineAsync(
        int workOrderId,
        SaveWorkOrderLineDto request,
        CancellationToken cancellationToken);
    Task UpdateLineAsync(
        int workOrderId,
        int lineId,
        UpdateWorkOrderLineDto request,
        CancellationToken cancellationToken);
    Task DeleteLineAsync(
        int workOrderId,
        int lineId,
        CancellationToken cancellationToken);
    Task StartAsync(int id, CancellationToken cancellationToken);
    Task CompleteAsync(int id, CancellationToken cancellationToken);
    Task PayAsync(int id, CancellationToken cancellationToken);
    Task CancelAsync(int id, CancellationToken cancellationToken);
}
