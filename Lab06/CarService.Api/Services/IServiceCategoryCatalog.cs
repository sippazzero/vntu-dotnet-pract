using CarService.Api.DTOs;

namespace CarService.Api.Services;

public interface IServiceCategoryCatalog
{
    Task<IReadOnlyList<ServiceCategoryDto>> GetAllAsync(CancellationToken cancellationToken);
    Task<ServiceCategoryDto> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<ServiceCategoryDto> CreateAsync(
        SaveServiceCategoryDto request,
        CancellationToken cancellationToken);
    Task UpdateAsync(
        int id,
        SaveServiceCategoryDto request,
        CancellationToken cancellationToken);
    Task DeleteAsync(int id, CancellationToken cancellationToken);
    Task<IReadOnlyList<ServiceDto>> GetServicesAsync(
        int id,
        CancellationToken cancellationToken);
}
