using CarService.Api.DTOs;
using CarService.Api.Errors;
using CarService.DAL.Data;
using CarService.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace CarService.Api.Services;

public sealed class ServiceCatalog : IServiceCatalog
{
    private readonly AppDbContext _db;

    public ServiceCatalog(AppDbContext db) => _db = db;

    public async Task<PagedResult<ServiceListItemDto>> GetAllAsync(
        ServiceQuery query,
        CancellationToken cancellationToken)
    {
        IQueryable<Service> filtered = _db.Services.AsNoTracking();

        if (query.CategoryId.HasValue)
        {
            filtered = filtered.Where(service =>
                service.ServiceCategoryId == query.CategoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            string search = query.Search.Trim().ToLower();
            filtered = filtered.Where(service =>
                service.Name.ToLower().Contains(search) ||
                service.Code.ToLower().Contains(search));
        }

        int totalCount = await filtered.CountAsync(cancellationToken);

        IOrderedQueryable<Service> ordered = query.SortBy switch
        {
            "normHours" when query.Desc =>
                filtered.OrderByDescending(service => service.NormHours),
            "normHours" =>
                filtered.OrderBy(service => service.NormHours),
            _ when query.Desc =>
                filtered.OrderByDescending(service => service.Price),
            _ => filtered.OrderBy(service => service.Price)
        };
        ordered = ordered.ThenBy(service => service.Id);

        IReadOnlyList<ServiceListItemDto> items = await ordered
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(service => new ServiceListItemDto(
                service.Id,
                service.Code,
                service.Name,
                service.ServiceCategory.Name,
                service.Price,
                service.NormHours))
            .ToListAsync(cancellationToken);

        int totalPages = (int)Math.Ceiling(totalCount / (double)query.PageSize);
        return new PagedResult<ServiceListItemDto>(
            items,
            query.Page,
            query.PageSize,
            totalCount,
            totalPages);
    }

    public async Task<ServiceDetailsDto> GetByIdAsync(
        int id,
        CancellationToken cancellationToken)
    {
        ServiceDetailsDto? service = await _db.Services
            .AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => new ServiceDetailsDto(
                item.Id,
                item.ServiceCategoryId,
                item.ServiceCategory.Name,
                item.Code,
                item.Name,
                item.Price,
                item.NormHours))
            .FirstOrDefaultAsync(cancellationToken);

        return service ?? throw new NotFoundException("Послуга", id);
    }

    public async Task<ServiceDetailsDto> CreateAsync(
        SaveServiceDto request,
        CancellationToken cancellationToken)
    {
        ServiceCategory? category = await _db.ServiceCategories
            .FirstOrDefaultAsync(item => item.Id == request.ServiceCategoryId, cancellationToken);
        if (category is null)
        {
            throw new NotFoundException("Категорія послуг", request.ServiceCategoryId);
        }

        string code = request.Code.Trim();
        if (await _db.Services.AnyAsync(service => service.Code == code, cancellationToken))
        {
            throw new ConflictException($"Послуга з кодом «{code}» уже існує.");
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

        return ToDetailsDto(service);
    }

    public async Task UpdateAsync(
        int id,
        SaveServiceDto request,
        CancellationToken cancellationToken)
    {
        Service? service = await _db.Services
            .Include(item => item.ServiceCategory)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (service is null)
        {
            throw new NotFoundException("Послуга", id);
        }

        ServiceCategory? category = await _db.ServiceCategories
            .FirstOrDefaultAsync(item => item.Id == request.ServiceCategoryId, cancellationToken);
        if (category is null)
        {
            throw new NotFoundException("Категорія послуг", request.ServiceCategoryId);
        }

        string code = request.Code.Trim();
        if (await _db.Services.AnyAsync(
                item => item.Id != id && item.Code == code,
                cancellationToken))
        {
            throw new ConflictException($"Послуга з кодом «{code}» уже існує.");
        }

        service.ServiceCategoryId = category.Id;
        service.ServiceCategory = category;
        service.Code = code;
        service.Name = request.Name.Trim();
        service.Price = request.Price;
        service.NormHours = request.NormHours;
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        Service? service = await _db.Services
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (service is null)
        {
            throw new NotFoundException("Послуга", id);
        }

        if (await _db.WorkOrderLines.AnyAsync(line => line.ServiceId == id, cancellationToken))
        {
            throw new ConflictException(
                "Неможливо видалити послугу, яку вже додано до замовлення на ремонт.");
        }

        _db.Services.Remove(service);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private static ServiceDetailsDto ToDetailsDto(Service service) =>
        new(
            service.Id,
            service.ServiceCategoryId,
            service.ServiceCategory.Name,
            service.Code,
            service.Name,
            service.Price,
            service.NormHours);
}
