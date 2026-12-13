using CarService.Api.Auth;
using CarService.BLL.DTOs;
using CarService.BLL.Errors;
using CarService.DAL.Data;
using CarService.DAL.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarService.Api.Controllers;

/// <summary>Реєструє користувачів і видає JWT-токени.</summary>
[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    AppDbContext db,
    IPasswordHasher<User> passwordHasher,
    TokenService tokens) : ControllerBase
{
    /// <summary>Реєструє нового клієнта з роллю Customer.</summary>
    [HttpPost("register")]
    [ProducesResponseType<MeDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MeDto>> Register(
        RegisterDto request,
        CancellationToken cancellationToken)
    {
        string email = request.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(
                user => user.Email == email,
                cancellationToken))
        {
            throw new ConflictException($"Користувач з email {email} уже існує.");
        }

        Role role = await db.Roles.FirstAsync(
            item => item.Name == RoleNames.Customer,
            cancellationToken);
        var user = new User
        {
            Email = email,
            RoleId = role.Id,
            CreatedAt = DateTime.UtcNow
        };
        user.PasswordHash =
            passwordHasher.HashPassword(user, request.Password);

        var client = new Client
        {
            FullName = request.FullName.Trim(),
            Phone = request.Phone.Trim(),
            User = user
        };
        db.Clients.Add(client);
        await db.SaveChangesAsync(cancellationToken);

        return Created(
            "/api/me",
            new MeDto(
                user.Id,
                user.Email,
                role.Name,
                client.Id,
                client.FullName));
    }

    /// <summary>Перевіряє email і пароль та видає JWT-токен.</summary>
    [HttpPost("login")]
    [ProducesResponseType<TokenDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<TokenDto>> Login(
        LoginDto request,
        CancellationToken cancellationToken)
    {
        string email = request.Email.Trim().ToLowerInvariant();
        User? user = await db.Users
            .Include(item => item.Role)
            .FirstOrDefaultAsync(
                item => item.Email == email,
                cancellationToken);

        if (user is null ||
            !user.IsActive ||
            passwordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                request.Password) == PasswordVerificationResult.Failed)
        {
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Не вдалося увійти",
                detail: "Неправильний email або пароль.");
        }

        return tokens.CreateToken(user);
    }
}
