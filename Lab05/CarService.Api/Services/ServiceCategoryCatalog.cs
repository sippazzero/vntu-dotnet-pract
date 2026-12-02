using CarService.Api.DTOs;
using CarService.DAL.Data;
using CarService.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace CarService.Api.Services;

public sealed class ServiceCategoryCatalog : IServiceCategoryCatalog
{
    private readonly AppDbContext _db;

    public ServiceCategoryCatalog(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<ServiceCategoryDto>> GetAllAsync(CancellationToken cancellationToken) =>
        await _db.ServiceCategories
            .AsNoTracking()
            .OrderBy(category => category.Name)
            .Select(category => new ServiceCategoryDto(category.Id, category.Name, category.Description))
            .ToListAsync(cancellationToken);

    public async Task<ServiceCategoryDto?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        await _db.ServiceCategories
            .AsNoTracking()
            .Where(category => category.Id == id)
            .Select(category => new ServiceCategoryDto(category.Id, category.Name, category.Description))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<CatalogOperation<ServiceCategoryDto>> CreateAsync(
        SaveServiceCategoryDto request,
        CancellationToken cancellationToken)
    {
        string name = request.Name.Trim();
        if (await _db.ServiceCategories.AnyAsync(category => category.Name == name, cancellationToken))
        {
            return CatalogOperation<ServiceCategoryDto>.Conflict(
                $"Категорія з назвою «{name}» уже існує.");
        }

        ServiceCategory category = new()
        {
            Name = name,
            Description = NormalizeDescription(request.Description)
        };
        _db.ServiceCategories.Add(category);
        await _db.SaveChangesAsync(cancellationToken);

        return CatalogOperation<ServiceCategoryDto>.Success(ToDto(category));
    }

    public async Task<CatalogOperation<bool>> UpdateAsync(
        int id,
        SaveServiceCategoryDto request,
        CancellationToken cancellationToken)
    {
        ServiceCategory? category = await _db.ServiceCategories
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (category is null)
        {
            return CatalogOperation<bool>.NotFound();
        }

        string name = request.Name.Trim();
        if (await _db.ServiceCategories.AnyAsync(
                item => item.Id != id && item.Name == name,
                cancellationToken))
        {
            return CatalogOperation<bool>.Conflict($"Категорія з назвою «{name}» уже існує.");
        }

        category.Name = name;
        category.Description = NormalizeDescription(request.Description);
        await _db.SaveChangesAsync(cancellationToken);
        return CatalogOperation<bool>.Success(true);
    }

    public async Task<CatalogOperation<bool>> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        ServiceCategory? category = await _db.ServiceCategories
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (category is null)
        {
            return CatalogOperation<bool>.NotFound();
        }

        if (await _db.Services.AnyAsync(service => service.ServiceCategoryId == id, cancellationToken))
        {
            return CatalogOperation<bool>.Conflict(
                "Неможливо видалити категорію, доки вона містить послуги.");
        }

        _db.ServiceCategories.Remove(category);
        await _db.SaveChangesAsync(cancellationToken);
        return CatalogOperation<bool>.Success(true);
    }

    public async Task<CatalogOperation<IReadOnlyList<ServiceDto>>> GetServicesAsync(
        int id,
        CancellationToken cancellationToken)
    {
        bool categoryExists = await _db.ServiceCategories
            .AnyAsync(category => category.Id == id, cancellationToken);
        if (!categoryExists)
        {
            return CatalogOperation<IReadOnlyList<ServiceDto>>.NotFound();
        }

        IReadOnlyList<ServiceDto> services = await _db.Services
            .AsNoTracking()
            .Where(service => service.ServiceCategoryId == id)
            .OrderBy(service => service.Code)
            .Select(service => new ServiceDto(
                service.Id,
                service.ServiceCategoryId,
                service.ServiceCategory.Name,
                service.Code,
                service.Name,
                service.Price,
                service.NormHours))
            .ToListAsync(cancellationToken);

        return CatalogOperation<IReadOnlyList<ServiceDto>>.Success(services);
    }

    private static ServiceCategoryDto ToDto(ServiceCategory category) =>
        new(category.Id, category.Name, category.Description);

    private static string? NormalizeDescription(string? description) =>
        string.IsNullOrWhiteSpace(description) ? null : description.Trim();
}
