using Library.Application.Interfaces;
using Library.Infrastructure.Data;
using Library.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Library.Infrastructure;

/// <summary>
/// Registers PostgreSQL persistence (EF Core 8 + Npgsql), database health checks,
/// and core infrastructure services.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();

        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddDbContext<LibraryDbContext>(options =>
                options.UseNpgsql(connectionString, npgsql =>
                {
                    npgsql.MigrationsAssembly(typeof(LibraryDbContext).Assembly.FullName);
                }));

            services.AddHealthChecks()
                .AddDbContextCheck<LibraryDbContext>(
                    name: "postgresql",
                    tags: ["ready"]);
        }
        else
        {
            services.AddHealthChecks();
        }

        return services;
    }
}
