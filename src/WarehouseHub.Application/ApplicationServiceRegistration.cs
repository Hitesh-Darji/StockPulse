using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace WarehouseHub.Application;

/// <summary>
/// Application DI registration.
/// </summary>
public static class ApplicationServiceRegistration
{
    /// <summary>
    /// Adds application services.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(ApplicationServiceRegistration).Assembly);
        services.AddAutoMapper(typeof(ApplicationServiceRegistration).Assembly);
        return services;
    }
}
