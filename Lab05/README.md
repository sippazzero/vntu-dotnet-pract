# Практична робота №5 — варіант 3

ASP.NET Core Web API для керування категоріями та послугами автосервісу. Проєкт використовує наданий data kit з EF Core і SQLite.

## Запуск

Потрібен .NET 10 SDK:

```powershell
dotnet run --project Lab05/CarService.Api/CarService.Api.csproj
```

У середовищі розробки інтерактивна документація Scalar доступна за адресою `http://localhost:5087/scalar`, OpenAPI — `/openapi/v1.json`. Приклади запитів до кожного маршруту є у `CarService.Api/CarService.Api.http`.

## API

- `api/service-categories` — CRUD категорій; `GET /{id}/services` повертає послуги категорії, відсортовані за кодом.
- `api/services` — CRUD послуг; перелік послуг сортується за назвою.
- DTO відокремлені від сутностей EF. Створення повертає `201 Created` з `Location`, оновлення й видалення — `204 No Content`, відсутні записи — `404`.
- Дублікати назв категорій і кодів послуг, а також видалення категорій із послугами або послуг, уже доданих до замовлень, повертають `409 Conflict`.
- SQLite database із навчального набору даних зберігається в `CarService.Api/app.db`.
