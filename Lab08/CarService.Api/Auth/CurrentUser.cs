using System.Security.Claims;
using CarService.BLL.Authentication;

namespace CarService.Api.Auth;

public sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public int UserId =>
        accessor.HttpContext?.User.GetUserId()
        ?? throw new InvalidOperationException(
            "Поточний користувач недоступний поза HTTP-запитом.");

    public string Role =>
        accessor.HttpContext?.User.FindFirstValue(AppClaims.Role)
        ?? throw new InvalidOperationException(
            "Роль поточного користувача недоступна.");
}
