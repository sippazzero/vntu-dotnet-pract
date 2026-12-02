using CarService.Api.DTOs;
using CarService.DAL.Data;
using CarService.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace CarService.Api.Services;

public sealed class ServiceCatalog : IServiceCatalog
{
    private readonly AppDbContext _db;

    public ServiceCatalog(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<ServiceDto>> GetAllAsync(CancellationToken cancellationToken) =>
        await _db.Services
            .AsNoTracking()
            .OrderBy(service => service.Name)
            .Select(service => new ServiceDto(
                service.Id,
                service.ServiceCategoryId,
                service.ServiceCategory.Name,
                service.Code,
                service.Name,
                service.Price,
                service.NormHours))
            .ToListAsync(cancellationToken);

    public async Task<ServiceDto?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        await _db.Services
            .AsNoTracking()
            .Where(service => service.Id == id)
            .Select(service => new ServiceDto(
                service.Id,
                service.ServiceCategoryId,
                service.ServiceCategory.Name,
                service.Code,
                service.Name,
                service.Price,
                service.NormHours))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<CatalogOperation<ServiceDto>> CreateAsync(
        SaveServiceDto request,
        CancellationToken cancellationToken)
    {
        ServiceCategory? category = await _db.ServiceCategories
            .FirstOrDefaultAsync(item => item.Id == request.ServiceCategoryId, cancellationToken);
        if (category is null)
        {
            return CatalogOperation<ServiceDto>.NotFound();
        }

        string code = request.Code.Trim();
        if (await _db.Services.AnyAsync(service => service.Code == code, cancellationToken))
        {
            return CatalogOperation<ServiceDto>.Conflict($"Послуга з кодом «{code}» уже існує.");
        }

        Service service = new()
        {
            ServiceCategoryId = category.Id,
            ServiceCategory = category,
            Code = code,
            Name = request.Name.Trim(),
            Price = request.Price,
            NormHours = request.NormHours
        };
        _db.Services.Add(service);
        await _db.SaveChangesAsync(cancellationToken);
        return CatalogOperation<ServiceDto>.Success(ToDto(service));
    }

    public async Task<CatalogOperation<bool>> UpdateAsync(
        int id,
        SaveServiceDto request,
        CancellationToken cancellationToken)
    {
        Service? service = await _db.Services
            .Include(item => item.ServiceCategory)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (service is null)
        {
            return CatalogOperation<bool>.NotFound();
        }

        ServiceCategory? category = await _db.ServiceCategories
            .FirstOrDefaultAsync(item => item.Id == request.ServiceCategoryId, cancellationToken);
        if (category is null)
        {
            return CatalogOperation<bool>.NotFound();
        }

        string code = request.Code.Trim();
        if (await _db.Services.AnyAsync(
                item => item.Id != id && item.Code == code,
                cancellationToken))
        {
            return CatalogOperation<bool>.Conflict($"Послуга з кодом «{code}» уже існує.");
        }

        service.ServiceCategoryId = category.Id;
        service.ServiceCategory = category;
        service.Code = code;
        service.Name = request.Name.Trim();
        service.Price = request.Price;
        service.NormHours = request.NormHours;
        await _db.SaveChangesAsync(cancellationToken);
        return CatalogOperation<bool>.Success(true);
    }

    public async Task<CatalogOperation<bool>> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        Service? service = await _db.Services
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (service is null)
        {
            return CatalogOperation<bool>.NotFound();
        }

        if (await _db.WorkOrderLines.AnyAsync(line => line.ServiceId == id, cancellationToken))
        {
            return CatalogOperation<bool>.Conflict(
                "Неможливо видалити послугу, яку вже додано до замовлення на ремонт.");
        }

        _db.Services.Remove(service);
        await _db.SaveChangesAsync(cancellationToken);
        return CatalogOperation<bool>.Success(true);
    }

    private static ServiceDto ToDto(Service service) =>
        new(
            service.Id,
            service.ServiceCategoryId,
            service.ServiceCategory.Name,
            service.Code,
            service.Name,
            service.Price,
            service.NormHours);
}
