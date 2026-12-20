using Microsoft.Extensions.DependencyInjection;

namespace Library.Application;

/// <summary>
/// Registers application-layer services and validators.
/// Business module services will be registered here in subsequent phases.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        return services;
    }
}
