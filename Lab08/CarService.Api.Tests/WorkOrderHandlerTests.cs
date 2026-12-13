using CarService.BLL.Authentication;
using CarService.BLL.DTOs;
using CarService.BLL.Errors;
using CarService.BLL.Handlers;
using CarService.BLL.Requests;
using CarService.DAL.Data;
using CarService.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace CarService.Api.Tests;

public sealed class WorkOrderHandlerTests
{
    [Fact]
    public async Task AddLine_Success_AddsLineToDatabase()
    {
        using var database = new TestDatabase();
        (Client client, Service service) = SeedClientAndService(database.Db);
        WorkOrder workOrder = SeedWorkOrder(database.Db, client, "АВ1111АА");
        var handler = new AddWorkOrderLineHandler(database.Db);

        WorkOrderLineDto result = await handler.Handle(
            new AddWorkOrderLineCommand(
                workOrder.Id,
                new SaveWorkOrderLineDto
                {
                    ServiceId = service.Id,
                    Comment = " Перевірка "
                }),
            CancellationToken.None);

        database.Db.ChangeTracker.Clear();
        WorkOrderLine saved = await database.Db.WorkOrderLines
            .SingleAsync(line => line.WorkOrderId == workOrder.Id);
        Assert.Equal(service.Id, result.ServiceId);
        Assert.Equal("Перевірка", saved.Comment);
        Assert.Equal(service.Price, saved.Price);
    }

    [Fact]
    public async Task AddLine_MissingWorkOrder_ThrowsNotFound()
    {
        using var database = new TestDatabase();
        (_, Service service) = SeedClientAndService(database.Db);
        var handler = new AddWorkOrderLineHandler(database.Db);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(
                new AddWorkOrderLineCommand(
                    999,
                    new SaveWorkOrderLineDto { ServiceId = service.Id }),
                CancellationToken.None));
    }

    [Fact]
    public async Task AddLine_DuplicateService_ThrowsConflict()
    {
        using var database = new TestDatabase();
        (Client client, Service service) = SeedClientAndService(database.Db);
        WorkOrder workOrder = SeedWorkOrder(database.Db, client, "АВ2222ББ");
        database.Db.WorkOrderLines.Add(new WorkOrderLine
        {
            WorkOrderId = workOrder.Id,
            ServiceId = service.Id,
            Price = service.Price
        });
        await database.Db.SaveChangesAsync();
        var handler = new AddWorkOrderLineHandler(database.Db);

        await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(
                new AddWorkOrderLineCommand(
                    workOrder.Id,
                    new SaveWorkOrderLineDto { ServiceId = service.Id }),
                CancellationToken.None));
    }

    [Fact]
    public async Task Start_Success_ChangesStatus()
    {
        using var database = new TestDatabase();
        (Client client, Service service) = SeedClientAndService(database.Db);
        WorkOrder workOrder = SeedWorkOrder(database.Db, client, "АВ3333ВВ");
        database.Db.WorkOrderLines.Add(new WorkOrderLine
        {
            WorkOrderId = workOrder.Id,
            ServiceId = service.Id,
            Price = service.Price
        });
        await database.Db.SaveChangesAsync();
        var handler = new StartWorkOrderHandler(database.Db);

        await handler.Handle(
            new StartWorkOrderCommand(workOrder.Id),
            CancellationToken.None);

        database.Db.ChangeTracker.Clear();
        WorkOrder saved = await database.Db.WorkOrders
            .SingleAsync(item => item.Id == workOrder.Id);
        Assert.Equal(WorkOrderStatus.InProgress, saved.Status);
    }

    [Fact]
    public async Task Start_MissingWorkOrder_ThrowsNotFound()
    {
        using var database = new TestDatabase();
        var handler = new StartWorkOrderHandler(database.Db);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(
                new StartWorkOrderCommand(999),
                CancellationToken.None));
    }

    [Fact]
    public async Task Start_EmptyWorkOrder_ThrowsBusinessRule()
    {
        using var database = new TestDatabase();
        (Client client, _) = SeedClientAndService(database.Db);
        WorkOrder workOrder = SeedWorkOrder(database.Db, client, "АВ4444ГГ");
        var handler = new StartWorkOrderHandler(database.Db);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            handler.Handle(
                new StartWorkOrderCommand(workOrder.Id),
                CancellationToken.None));
    }

    [Fact]
    public async Task GetWorkOrders_CustomerSeesOnlyOwn()
    {
        using var database = new TestDatabase();
        (Client ownClient, _) =
            SeedClientAndService(database.Db, userId: 10);
        Client otherClient = SeedClient(database.Db, userId: 20);
        WorkOrder own = SeedWorkOrder(database.Db, ownClient, "АВ5555ДД");
        SeedWorkOrder(database.Db, otherClient, "АВ6666ЕЕ");
        Mock<ICurrentUser> currentUser = CreateCurrentUser(
            10,
            RoleNames.Customer);
        var handler = new GetWorkOrdersHandler(
            database.Db,
            currentUser.Object);

        PagedResult<WorkOrderListItemDto> result = await handler.Handle(
            new GetWorkOrdersQuery(
                new WorkOrderQuery { Page = 1, PageSize = 10 }),
            CancellationToken.None);

        Assert.Single(result.Items);
        Assert.Equal(own.Id, result.Items[0].Id);
    }

    [Fact]
    public async Task GetWorkOrders_StaffSeesAll()
    {
        using var database = new TestDatabase();
        (Client firstClient, _) = SeedClientAndService(database.Db, userId: 10);
        Client secondClient = SeedClient(database.Db, userId: 20);
        SeedWorkOrder(database.Db, firstClient, "АВ7777ЖЖ");
        SeedWorkOrder(database.Db, secondClient, "АВ8888ЗЗ");
        Mock<ICurrentUser> currentUser = CreateCurrentUser(
            99,
            RoleNames.Staff);
        var handler = new GetWorkOrdersHandler(
            database.Db,
            currentUser.Object);

        PagedResult<WorkOrderListItemDto> result = await handler.Handle(
            new GetWorkOrdersQuery(
                new WorkOrderQuery { Page = 1, PageSize = 10 }),
            CancellationToken.None);

        Assert.Equal(2, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
    }

    [Fact]
    public async Task CreateWorkOrder_ActivePlate_ThrowsConflict()
    {
        using var database = new TestDatabase();
        (Client client, _) = SeedClientAndService(database.Db, userId: 10);
        SeedWorkOrder(database.Db, client, "АВ9999ИК");
        Mock<ICurrentUser> currentUser = CreateCurrentUser(
            10,
            RoleNames.Customer);
        var timeProvider = new Mock<TimeProvider>();
        timeProvider.Setup(item => item.GetUtcNow())
            .Returns(new DateTimeOffset(2026, 1, 2, 12, 0, 0, TimeSpan.Zero));
        var handler = new CreateWorkOrderHandler(
            database.Db,
            currentUser.Object,
            timeProvider.Object);

        await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(
                new CreateWorkOrderCommand(
                    new CreateWorkOrderDto
                    {
                        CarModel = "Toyota",
                        PlateNumber = "ав9999ик"
                    }),
                CancellationToken.None));
    }

    private static (Client, Service) SeedClientAndService(
        AppDbContext db,
        int userId = 10)
    {
        Client client = SeedClient(db, userId);
        var category = new ServiceCategory
        {
            Name = "Діагностика",
            Description = "Перевірка"
        };
        var service = new Service
        {
            ServiceCategory = category,
            Code = "EN-001",
            Name = "Комп'ютерна діагностика",
            Price = 1200,
            NormHours = 1
        };
        db.AddRange(category, service);
        db.SaveChanges();
        return (client, service);
    }

    private static Client SeedClient(AppDbContext db, int userId)
    {
        Role role = db.Roles.FirstOrDefault(
            item => item.Name == RoleNames.Customer)
            ?? new Role { Name = RoleNames.Customer };
        var user = new User
        {
            Id = userId,
            Email = $"customer-{userId}@example.com",
            PasswordHash = "hash",
            Role = role,
            CreatedAt = new DateTime(2026, 1, 1)
        };
        var client = new Client
        {
            User = user,
            FullName = $"Клієнт {userId}",
            Phone = "+380000000000"
        };
        db.Add(client);
        db.SaveChanges();
        return client;
    }

    private static WorkOrder SeedWorkOrder(
        AppDbContext db,
        Client client,
        string plateNumber)
    {
        var workOrder = new WorkOrder
        {
            Client = client,
            CarModel = "Toyota",
            PlateNumber = plateNumber,
            CreatedAt = new DateTime(2026, 1, 1),
            Status = WorkOrderStatus.New
        };
        db.WorkOrders.Add(workOrder);
        db.SaveChanges();
        return workOrder;
    }

    private static Mock<ICurrentUser> CreateCurrentUser(
        int userId,
        string role)
    {
        var mock = new Mock<ICurrentUser>();
        mock.SetupGet(item => item.UserId).Returns(userId);
        mock.SetupGet(item => item.Role).Returns(role);
        return mock;
    }
}
