using CarService.BLL.DTOs;
using MediatR;

namespace CarService.BLL.Requests;

public sealed record GetServiceCategoriesQuery
    : IRequest<IReadOnlyList<ServiceCategoryDto>>;

public sealed record GetServiceCategoryByIdQuery(int Id)
    : IRequest<ServiceCategoryDto>;

public sealed record CreateServiceCategoryCommand(
    SaveServiceCategoryDto Request) : IRequest<ServiceCategoryDto>;

public sealed record UpdateServiceCategoryCommand(
    int Id,
    SaveServiceCategoryDto Request) : IRequest;

public sealed record DeleteServiceCategoryCommand(int Id) : IRequest;

public sealed record GetCategoryServicesQuery(int Id)
    : IRequest<IReadOnlyList<ServiceDto>>;

public sealed record GetServicesQuery(ServiceQuery Query)
    : IRequest<PagedResult<ServiceListItemDto>>;

public sealed record GetServiceByIdQuery(int Id)
    : IRequest<ServiceDetailsDto>;

public sealed record CreateServiceCommand(
    SaveServiceDto Request) : IRequest<ServiceDetailsDto>;

public sealed record UpdateServiceCommand(
    int Id,
    SaveServiceDto Request) : IRequest;

public sealed record DeleteServiceCommand(int Id) : IRequest;
