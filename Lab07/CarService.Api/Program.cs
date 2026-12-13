using System.Text;
using System.Text.Json.Serialization;
using CarService.Api.Auth;
using CarService.Api.Middleware;
using CarService.Api.Services;
using CarService.DAL.Data;
using CarService.DAL.Entities;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;

namespace CarService.Api;

internal static class Program
{
    public static void Main(string[] args)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
        string configuredConnectionString = builder.Configuration.GetConnectionString("CarService")
            ?? throw new InvalidOperationException("Connection string 'CarService' is not configured.");
        SqliteConnectionStringBuilder connectionString = new(configuredConnectionString)
        {
            DataSource = Path.GetFullPath(
                new SqliteConnectionStringBuilder(configuredConnectionString).DataSource,
                builder.Environment.ContentRootPath)
        };

        JwtOptions jwt = builder.Configuration
            .GetSection(JwtOptions.SectionName)
            .Get<JwtOptions>() ?? new JwtOptions();
        if (Encoding.UTF8.GetByteCount(jwt.Key) < 32)
        {
            throw new InvalidOperationException(
                "Jwt:Key не задано або він коротший за 32 байти. Перевірте User Secrets.");
        }

        builder.Services.Configure<JwtOptions>(
            builder.Configuration.GetSection(JwtOptions.SectionName));
        builder.Services.AddSingleton<TokenService>();
        builder.Services.AddSingleton<
            IPasswordHasher<User>,
            PasswordHasher<User>>();
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey =
                        new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                    NameClaimType = AppClaims.Email,
                    RoleClaimType = AppClaims.Role
                };
            });
        builder.Services.AddAuthorizationBuilder()
            .AddPolicy(
                Policies.AdminOnly,
                policy => policy.RequireRole(RoleNames.Admin))
            .AddPolicy(
                Policies.StaffOnly,
                policy => policy.RequireRole(
                    RoleNames.Admin,
                    RoleNames.Staff));

        builder.Services.AddControllers()
            .AddJsonOptions(options =>
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        builder.Services.AddOpenApi(options =>
            options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());
        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<AppExceptionHandler>();
        builder.Services.AddDbContext<AppDbContext>(options =>
            options.UseSqlite(connectionString.ToString()));
        builder.Services.AddScoped<IServiceCategoryCatalog, ServiceCategoryCatalog>();
        builder.Services.AddScoped<IServiceCatalog, ServiceCatalog>();
        builder.Services.AddScoped<IWorkOrderCatalog, WorkOrderCatalog>();

        WebApplication app = builder.Build();
        app.UseExceptionHandler();
        app.UseStatusCodePages();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.MapScalarApiReference(options =>
                options.AddPreferredSecuritySchemes(["Bearer"]));
        }

        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        app.Run();
    }
}
