using CarService.BLL.DTOs;
using CarService.BLL.Errors;
using CarService.BLL.Extensions;
using CarService.BLL.Requests;
using CarService.DAL.Data;
using CarService.DAL.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using static CarService.BLL.Handlers.CatalogMapping;

namespace CarService.BLL.Handlers;

public sealed class GetServiceCategoriesHandler(AppDbContext db)
    : IRequestHandler<GetServiceCategoriesQuery, IReadOnlyList<ServiceCategoryDto>>
{
    public async Task<IReadOnlyList<ServiceCategoryDto>> Handle(
        GetServiceCategoriesQuery request,
        CancellationToken cancellationToken) =>
        await db.ServiceCategories
            .AsNoTracking()
            .OrderBy(category => category.Name)
            .Select(category => new ServiceCategoryDto(
                category.Id,
                category.Name,
                category.Description))
            .ToListAsync(cancellationToken);
}

public sealed class GetServiceCategoryByIdHandler(AppDbContext db)
    : IRequestHandler<GetServiceCategoryByIdQuery, ServiceCategoryDto>
{
    public async Task<ServiceCategoryDto> Handle(
        GetServiceCategoryByIdQuery request,
        CancellationToken cancellationToken)
    {
        ServiceCategoryDto? category = await db.ServiceCategories
            .AsNoTracking()
            .Where(item => item.Id == request.Id)
            .Select(item => new ServiceCategoryDto(
                item.Id,
                item.Name,
                item.Description))
            .FirstOrDefaultAsync(cancellationToken);

        return category ?? throw new NotFoundException("Категорія послуг", request.Id);
    }
}

public sealed class CreateServiceCategoryHandler(AppDbContext db)
    : IRequestHandler<CreateServiceCategoryCommand, ServiceCategoryDto>
{
    public async Task<ServiceCategoryDto> Handle(
        CreateServiceCategoryCommand request,
        CancellationToken cancellationToken)
    {
        string name = request.Request.Name.Trim();
        if (await db.ServiceCategories.AnyAsync(
                category => category.Name == name,
                cancellationToken))
        {
            throw new ConflictException($"Категорія з назвою «{name}» уже існує.");
        }

        ServiceCategory category = new()
        {
            Name = name,
            Description = NormalizeDescription(request.Request.Description)
        };
        db.ServiceCategories.Add(category);
        await db.SaveChangesAsync(cancellationToken);
        return new ServiceCategoryDto(
            category.Id,
            category.Name,
            category.Description);
    }
}

public sealed class UpdateServiceCategoryHandler(AppDbContext db)
    : IRequestHandler<UpdateServiceCategoryCommand>
{
    public async Task Handle(
        UpdateServiceCategoryCommand request,
        CancellationToken cancellationToken)
    {
        ServiceCategory? category = await db.ServiceCategories
            .FirstOrDefaultAsync(item => item.Id == request.Id, cancellationToken);
        if (category is null)
        {
            throw new NotFoundException("Категорія послуг", request.Id);
        }

        string name = request.Request.Name.Trim();
        if (await db.ServiceCategories.AnyAsync(
                item => item.Id != request.Id && item.Name == name,
                cancellationToken))
        {
            throw new ConflictException($"Категорія з назвою «{name}» уже існує.");
        }

        category.Name = name;
        category.Description = NormalizeDescription(request.Request.Description);
        await db.SaveChangesAsync(cancellationToken);
    }
}

public sealed class DeleteServiceCategoryHandler(AppDbContext db)
    : IRequestHandler<DeleteServiceCategoryCommand>
{
    public async Task Handle(
        DeleteServiceCategoryCommand request,
        CancellationToken cancellationToken)
    {
        ServiceCategory? category = await db.ServiceCategories
            .FirstOrDefaultAsync(item => item.Id == request.Id, cancellationToken);
        if (category is null)
        {
            throw new NotFoundException("Категорія послуг", request.Id);
        }

        if (await db.Services.AnyAsync(
                service => service.ServiceCategoryId == request.Id,
                cancellationToken))
        {
            throw new ConflictException(
                "Неможливо видалити категорію, доки вона містить послуги.");
        }

        db.ServiceCategories.Remove(category);
        await db.SaveChangesAsync(cancellationToken);
    }
}

public sealed class GetCategoryServicesHandler(AppDbContext db)
    : IRequestHandler<GetCategoryServicesQuery, IReadOnlyList<ServiceDto>>
{
    public async Task<IReadOnlyList<ServiceDto>> Handle(
        GetCategoryServicesQuery request,
        CancellationToken cancellationToken)
    {
        bool exists = await db.ServiceCategories
            .AnyAsync(category => category.Id == request.Id, cancellationToken);
        if (!exists)
        {
            throw new NotFoundException("Категорія послуг", request.Id);
        }

        return await db.Services
            .AsNoTracking()
            .Where(service => service.ServiceCategoryId == request.Id)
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
    }
}

public sealed class GetServicesHandler(AppDbContext db)
    : IRequestHandler<GetServicesQuery, PagedResult<ServiceListItemDto>>
{
    public async Task<PagedResult<ServiceListItemDto>> Handle(
        GetServicesQuery request,
        CancellationToken cancellationToken)
    {
        ServiceQuery query = request.Query;
        IQueryable<Service> filtered = db.Services.AsNoTracking();

        if (query.CategoryId.HasValue)
        {
            filtered = filtered.Where(
                service => service.ServiceCategoryId == query.CategoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            string search = query.Search.Trim().ToLower();
            filtered = filtered.Where(service =>
                service.Name.ToLower().Contains(search) ||
                service.Code.ToLower().Contains(search));
        }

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

        return await ordered
            .ThenBy(service => service.Id)
            .Select(service => new ServiceListItemDto(
                service.Id,
                service.Code,
                service.Name,
                service.ServiceCategory.Name,
                service.Price,
                service.NormHours))
            .ToPagedResultAsync(
                query.Page,
                query.PageSize,
                cancellationToken);
    }
}

public sealed class GetServiceByIdHandler(AppDbContext db)
    : IRequestHandler<GetServiceByIdQuery, ServiceDetailsDto>
{
    public async Task<ServiceDetailsDto> Handle(
        GetServiceByIdQuery request,
        CancellationToken cancellationToken)
    {
        ServiceDetailsDto? service = await db.Services
            .AsNoTracking()
            .Where(item => item.Id == request.Id)
            .Select(item => new ServiceDetailsDto(
                item.Id,
                item.ServiceCategoryId,
                item.ServiceCategory.Name,
                item.Code,
                item.Name,
                item.Price,
                item.NormHours))
            .FirstOrDefaultAsync(cancellationToken);

        return service ?? throw new NotFoundException("Послуга", request.Id);
    }
}

public sealed class CreateServiceHandler(AppDbContext db)
    : IRequestHandler<CreateServiceCommand, ServiceDetailsDto>
{
    public async Task<ServiceDetailsDto> Handle(
        CreateServiceCommand request,
        CancellationToken cancellationToken)
    {
        ServiceCategory? category = await db.ServiceCategories
            .FirstOrDefaultAsync(
                item => item.Id == request.Request.ServiceCategoryId,
                cancellationToken);
        if (category is null)
        {
            throw new NotFoundException(
                "Категорія послуг",
                request.Request.ServiceCategoryId);
        }

        string code = request.Request.Code.Trim();
        if (await db.Services.AnyAsync(
                service => service.Code == code,
                cancellationToken))
        {
            throw new ConflictException($"Послуга з кодом «{code}» уже існує.");
        }

        Service service = new()
        {
            ServiceCategoryId = category.Id,
            ServiceCategory = category,
            Code = code,
            Name = request.Request.Name.Trim(),
            Price = request.Request.Price,
            NormHours = request.Request.NormHours
        };
        db.Services.Add(service);
        await db.SaveChangesAsync(cancellationToken);
        return ToDetailsDto(service);
    }
}

public sealed class UpdateServiceHandler(AppDbContext db)
    : IRequestHandler<UpdateServiceCommand>
{
    public async Task Handle(
        UpdateServiceCommand request,
        CancellationToken cancellationToken)
    {
        Service? service = await db.Services
            .Include(item => item.ServiceCategory)
            .FirstOrDefaultAsync(item => item.Id == request.Id, cancellationToken);
        if (service is null)
        {
            throw new NotFoundException("Послуга", request.Id);
        }

        ServiceCategory? category = await db.ServiceCategories
            .FirstOrDefaultAsync(
                item => item.Id == request.Request.ServiceCategoryId,
                cancellationToken);
        if (category is null)
        {
            throw new NotFoundException(
                "Категорія послуг",
                request.Request.ServiceCategoryId);
        }

        string code = request.Request.Code.Trim();
        if (await db.Services.AnyAsync(
                item => item.Id != request.Id && item.Code == code,
                cancellationToken))
        {
            throw new ConflictException($"Послуга з кодом «{code}» уже існує.");
        }

        service.ServiceCategoryId = category.Id;
        service.ServiceCategory = category;
        service.Code = code;
        service.Name = request.Request.Name.Trim();
        service.Price = request.Request.Price;
        service.NormHours = request.Request.NormHours;
        await db.SaveChangesAsync(cancellationToken);
    }
}

public sealed class DeleteServiceHandler(AppDbContext db)
    : IRequestHandler<DeleteServiceCommand>
{
    public async Task Handle(
        DeleteServiceCommand request,
        CancellationToken cancellationToken)
    {
        Service? service = await db.Services
            .FirstOrDefaultAsync(item => item.Id == request.Id, cancellationToken);
        if (service is null)
        {
            throw new NotFoundException("Послуга", request.Id);
        }

        if (await db.WorkOrderLines.AnyAsync(
                line => line.ServiceId == request.Id,
                cancellationToken))
        {
            throw new ConflictException(
                "Неможливо видалити послугу, яку вже додано до замовлення на ремонт.");
        }

        db.Services.Remove(service);
        await db.SaveChangesAsync(cancellationToken);
    }
}

internal static class CatalogMapping
{
    public static ServiceDetailsDto ToDetailsDto(Service service) =>
        new(
            service.Id,
            service.ServiceCategoryId,
            service.ServiceCategory.Name,
            service.Code,
            service.Name,
            service.Price,
            service.NormHours);

    public static string? NormalizeDescription(string? description) =>
        string.IsNullOrWhiteSpace(description) ? null : description.Trim();
}
