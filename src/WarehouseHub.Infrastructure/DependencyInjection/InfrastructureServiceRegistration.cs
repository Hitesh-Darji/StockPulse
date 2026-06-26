using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WarehouseHub.Application.Abstractions;
using WarehouseHub.Infrastructure.Persistence;
using WarehouseHub.Infrastructure.Security;
using WarehouseHub.Infrastructure.Services;

namespace WarehouseHub.Infrastructure.DependencyInjection;

/// <summary>
/// Infrastructure DI registration.
/// </summary>
public static class InfrastructureServiceRegistration
{
    /// <summary>
    /// Adds infrastructure services.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));

        services.AddDbContext<WarehouseHubDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IPasswordHasher, PasswordHasherService>();
        services.AddScoped<AuthService>();
        services.AddScoped<InventoryService>();
        services.AddScoped<StockValidationService>();
        return services;
    }
}
