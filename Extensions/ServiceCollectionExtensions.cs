using InsuranceWebApp.Data;
using InsuranceWebApp.Repository;
using InsuranceWebApp.Services;

using Microsoft.EntityFrameworkCore;

namespace InsuranceWebApp.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Database Context
        var connectionString = configuration.GetConnectionString("InsuranceConnection")
            ?? throw new InvalidOperationException("Connection string is not found");

        services.AddDbContext<HospitalDbContext>(options =>
            options.UseSqlServer(connectionString));

        // MBTiles Provider
        services.AddSingleton(sp =>
        {
            var path = configuration["MBTilesPath"] ?? string.Empty;
            return new MBTileProvider(path);
        });

        // Application Services
        services.AddScoped<IMapService, MapService>();
        services.AddScoped<IHospitalRepository, HospitalRepository>();
        services.AddScoped<ILocationRepository, LocationRepository>();
        services.AddScoped<ExportService>();

        // File import (CSV/Excel) - htmx sends the antiforgery token via this header
        services.AddSingleton<IFileProcessor, CsvFileProcessor>();
        services.AddSingleton<IFileProcessor, ExcelFileProcessor>();
        services.AddSingleton<FileProcessorFactory>();
        services.AddAntiforgery(options => options.HeaderName = "X-CSRF-TOKEN");

        return services;
    }
}
