namespace CarService.Api.Services;

public enum CatalogOperationStatus
{
    Success,
    NotFound,
    Conflict
}

public sealed record CatalogOperation<T>(
    CatalogOperationStatus Status,
    T? Value = default,
    string? Message = null)
{
    public static CatalogOperation<T> Success(T value) =>
        new(CatalogOperationStatus.Success, value);

    public static CatalogOperation<T> NotFound() =>
        new(CatalogOperationStatus.NotFound);

    public static CatalogOperation<T> Conflict(string message) =>
        new(CatalogOperationStatus.Conflict, Message: message);
}
