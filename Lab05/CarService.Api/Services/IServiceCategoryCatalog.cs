using CarService.Api.DTOs;

namespace CarService.Api.Services;

public interface IServiceCategoryCatalog
{
    Task<IReadOnlyList<ServiceCategoryDto>> GetAllAsync(CancellationToken cancellationToken);
    Task<ServiceCategoryDto?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<CatalogOperation<ServiceCategoryDto>> CreateAsync(
        SaveServiceCategoryDto request,
        CancellationToken cancellationToken);
    Task<CatalogOperation<bool>> UpdateAsync(
        int id,
        SaveServiceCategoryDto request,
        CancellationToken cancellationToken);
    Task<CatalogOperation<bool>> DeleteAsync(int id, CancellationToken cancellationToken);
    Task<CatalogOperation<IReadOnlyList<ServiceDto>>> GetServicesAsync(
        int id,
        CancellationToken cancellationToken);
}
