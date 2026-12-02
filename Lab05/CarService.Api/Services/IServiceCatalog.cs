using CarService.Api.DTOs;

namespace CarService.Api.Services;

public interface IServiceCatalog
{
    Task<IReadOnlyList<ServiceDto>> GetAllAsync(CancellationToken cancellationToken);
    Task<ServiceDto?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<CatalogOperation<ServiceDto>> CreateAsync(
        SaveServiceDto request,
        CancellationToken cancellationToken);
    Task<CatalogOperation<bool>> UpdateAsync(
        int id,
        SaveServiceDto request,
        CancellationToken cancellationToken);
    Task<CatalogOperation<bool>> DeleteAsync(int id, CancellationToken cancellationToken);
}
