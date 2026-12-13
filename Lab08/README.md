# Практична робота №8 — варіант 3

Трирівневий ASP.NET Core Web API для керування каталогом послуг і замовленнями на ремонт. Проєкт продовжує ПР №5–7: API → BLL → DAL, CQRS через MediatR та модульні тести xUnit + Moq.

## Запуск

Потрібен .NET 10 SDK:

```powershell
dotnet run --project Lab08/CarService.Api/CarService.Api.csproj
```

У середовищі розробки інтерактивна документація Scalar доступна за адресою `http://localhost:5087/scalar`, OpenAPI — `/openapi/v1.json`. Приклади запитів до кожного маршруту є у `CarService.Api/CarService.Api.http`.

## Архітектура

- `CarService.Api` — контролери, JWT, авторизація, middleware та `CurrentUser`.
- `CarService.BLL` — DTO, винятки, `ICurrentUser`, запити/команди MediatR і обробники.
- `CarService.DAL` — сутності EF Core та `AppDbContext`.
- `CarService.Api.Tests` — модульні тести обробників із SQLite у пам'яті та Moq.

Контролери отримують лише `IMediator`. `BLL` не посилається на ASP.NET Core. Поточний час передається через `TimeProvider`.

## API

- `api/service-categories` — CRUD категорій; `GET /{id}/services` повертає послуги категорії.
- `api/services` — CRUD послуг та пагінований каталог із фільтрами `categoryId`, `search`, сортуванням за ціною або нормогодинами.
- `api/work-orders` — пагінований список, деталі, створення, додавання/зміна/видалення робіт та дії статусів `start`, `complete`, `pay`, `cancel`.
- `api/auth/register`, `api/auth/login` — реєстрація Customer і JWT-вхід.
- `api/me`, `api/me/work-orders` — дані поточного користувача та його замовлення.
- `api/users` — адміністрування користувачів лише для Admin.
- `api/clients` — профілі клієнтів для Staff/Admin.
- Customer бачить і змінює лише свої замовлення; додавати роботи може лише Staff/Admin.
- DTO відокремлені від сутностей EF. Вхідні дані перевіряються DataAnnotations.
- Передбачувані помилки перетворюються в RFC 7807 ProblemDetails: `400`, `404`, `409`, `422`; непередбачувані помилки — у `500` без деталей.
- Помилки автентифікації й авторизації повертаються у `401`/`403` у форматі ProblemDetails.
- Ключ JWT зберігається в User Secrets, у `appsettings.json` — порожній `"Key": ""`.
- Статуси замовлення в JSON серіалізуються рядком.
- SQLite database із навчального набору даних зберігається в `CarService.Api/app.db`.
- Визначені правила варіанта 3:
  - послугу не можна додати до замовлення двічі (`409`);
  - порожнє замовлення не можна розпочати (`422`);
  - на один держномер допускається лише одне активне замовлення (`409`);
  - сума замовлення обчислюється в `WorkOrderDetailsDto`.
