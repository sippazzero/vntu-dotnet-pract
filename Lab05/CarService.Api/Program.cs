using System.Text.Json.Serialization;
using CarService.Api.Middleware;
using CarService.Api.Services;
using CarService.DAL.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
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

        builder.Services.AddControllers()
            .AddJsonOptions(options =>
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        builder.Services.AddOpenApi();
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
            app.MapScalarApiReference();
        }

        app.MapControllers();
        app.Run();
    }
}
