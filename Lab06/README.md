# Практична робота №6 — варіант 3

ASP.NET Core Web API для керування каталогом послуг і замовленнями на ремонт. Проєкт продовжує ПР №5 і використовує data kit з EF Core і SQLite.

## Запуск

Потрібен .NET 10 SDK:

```powershell
dotnet run --project Lab06/CarService.Api/CarService.Api.csproj
```

У середовищі розробки інтерактивна документація Scalar доступна за адресою `http://localhost:5087/scalar`, OpenAPI — `/openapi/v1.json`. Приклади запитів до кожного маршруту є у `CarService.Api/CarService.Api.http`.

## API

- `api/service-categories` — CRUD категорій; `GET /{id}/services` повертає послуги категорії.
- `api/services` — CRUD послуг та пагінований каталог із фільтрами `categoryId`, `search`, сортуванням за ціною або нормогодинами.
- `api/work-orders` — пагінований список, деталі, створення, додавання/зміна/видалення робіт та дії статусів `start`, `complete`, `pay`, `cancel`.
- DTO відокремлені від сутностей EF. Вхідні дані перевіряються DataAnnotations.
- Передбачувані помилки перетворюються в RFC 7807 ProblemDetails: `400`, `404`, `409`, `422`; непередбачувані помилки — у `500` без деталей.
- Статуси замовлення в JSON серіалізуються рядком.
- SQLite database із навчального набору даних зберігається в `CarService.Api/app.db`.
