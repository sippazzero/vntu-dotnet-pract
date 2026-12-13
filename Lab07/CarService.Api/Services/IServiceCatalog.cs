using CarService.Api.DTOs;

namespace CarService.Api.Services;

public interface IServiceCatalog
{
    Task<PagedResult<ServiceListItemDto>> GetAllAsync(
        ServiceQuery query,
        CancellationToken cancellationToken);
    Task<ServiceDetailsDto> GetByIdAsync(
        int id,
        CancellationToken cancellationToken);
    Task<ServiceDetailsDto> CreateAsync(
        SaveServiceDto request,
        CancellationToken cancellationToken);
    Task UpdateAsync(
        int id,
        SaveServiceDto request,
        CancellationToken cancellationToken);
    Task DeleteAsync(int id, CancellationToken cancellationToken);
}
