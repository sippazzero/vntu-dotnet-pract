using System.Security.Claims;
using CarService.Api.Auth;
using CarService.BLL.DTOs;
using CarService.DAL.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;

namespace CarService.Api.Tests;

public sealed class AuthTests
{
    [Fact]
    public void CreateToken_UsesExpectedClaimsAndLifetime()
    {
        var options = Options.Create(new JwtOptions
        {
            Issuer = "CarService.Api",
            Audience = "CarService.Client",
            Key = "test-key-that-is-at-least-32-bytes-long",
            ExpiresMinutes = 60
        });
        var service = new TokenService(options);
        var user = new User
        {
            Id = 42,
            Email = "customer@example.com",
            Role = new Role { Name = RoleNames.Customer }
        };

        var before = DateTime.UtcNow;
        TokenDto token = service.CreateToken(user);
        var after = DateTime.UtcNow;

        JsonWebToken jwt = new JsonWebTokenHandler().ReadJsonWebToken(token.AccessToken);
        Assert.Equal("42", jwt.Claims.Single(c => c.Type == AppClaims.UserId).Value);
        Assert.Equal("customer@example.com", jwt.Claims.Single(c => c.Type == AppClaims.Email).Value);
        Assert.Equal(RoleNames.Customer, jwt.Claims.Single(c => c.Type == AppClaims.Role).Value);
        Assert.Equal("CarService.Api", jwt.Issuer);
        Assert.Equal("CarService.Client", jwt.Audiences.Single());
        Assert.InRange(token.ExpiresAt, before.AddMinutes(60), after.AddMinutes(60));
    }

    [Fact]
    public void GetUserId_ReturnsSubjectClaim()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(AppClaims.UserId, "17")
        ]));

        Assert.Equal(17, principal.GetUserId());
    }

    [Theory]
    [InlineData(RoleNames.Staff, true)]
    [InlineData(RoleNames.Admin, true)]
    [InlineData(RoleNames.Customer, false)]
    public void IsStaff_UsesStaffAndAdminRoles(string role, bool expected)
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(AppClaims.Role, role)
        ], "Bearer", AppClaims.Email, AppClaims.Role));

        Assert.Equal(expected, principal.IsStaff());
    }
}
