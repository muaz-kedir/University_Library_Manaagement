using Library.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Library.Tests.Fixtures;

/// <summary>
/// WebApplicationFactory configured for foundation and module integration tests
/// using the live PostgreSQL test database when ULMS_TEST_CONNECTION_STRING is provided.
/// </summary>
public sealed class ApiFoundationFactory : WebApplicationFactory<Program>
{
    static ApiFoundationFactory()
    {
        // Prevent parallel WebApplicationFactory hosts from exhausting Linux's default 128 inotify limit.
        // Strictly scoped to the test process; production hosting configuration is unaffected.
        if (Environment.GetEnvironmentVariable("DOTNET_HOSTBUILDER__RELOADCONFIGONCHANGE") is null)
        {
            Environment.SetEnvironmentVariable("DOTNET_HOSTBUILDER__RELOADCONFIGONCHANGE", "false");
        }
    }

    private readonly string _environmentName;
    private readonly IDictionary<string, string?> _overrides;

    public ApiFoundationFactory(
        string environmentName = "Development",
        IDictionary<string, string?>? overrides = null)
    {
        _environmentName = environmentName;
        _overrides = overrides ?? new Dictionary<string, string?>();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var baseConn = Environment.GetEnvironmentVariable("ULMS_TEST_CONNECTION_STRING")
                       ?? Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
                       ?? string.Empty;

        var settings = new Dictionary<string, string?>
        {
            ["Database:SeedOnStartup"] = "false",
            ["BackgroundJobs:Enabled"] = "false",
            ["Smtp:Enabled"] = "false",
            ["Jwt:Issuer"] = "HaramayaULMS.Test",
            ["Jwt:Audience"] = "HaramayaULMS.Test.Staff",
            ["Jwt:SecretKey"] = "ThisIsOnlyATestSigningKeyWithMoreThan32Chars!",
            ["Jwt:ExpirationMinutes"] = "30",
            ["Cors:AllowedOrigins:0"] = "http://localhost:5173",
            ["Swagger:Enabled"] = _environmentName == "Development" ? "true" : "false"
        };

        // Only override DefaultConnection when explicitly supplied via env var or test overrides,
        // so user-secrets / appsettings.Development.json are not clobbered with an empty string.
        if (!string.IsNullOrWhiteSpace(baseConn))
        {
            settings["ConnectionStrings:DefaultConnection"] = baseConn;
        }

        foreach (var kv in _overrides)
        {
            settings[kv.Key] = kv.Value;
        }

        builder.UseEnvironment(_environmentName);
        foreach (var kv in settings)
        {
            if (kv.Value is not null)
            {
                builder.UseSetting(kv.Key, kv.Value);
            }
        }

        builder.ConfigureAppConfiguration((_, configBuilder) =>
        {
            configBuilder.AddInMemoryCollection(settings);
        });

        // Explicitly rebind LibraryDbContext so each isolated test factory always targets its own DB.
        if (settings.TryGetValue("ConnectionStrings:DefaultConnection", out var effectiveConn) &&
            !string.IsNullOrWhiteSpace(effectiveConn))
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<LibraryDbContext>>();
                services.RemoveAll<LibraryDbContext>();
                services.AddDbContext<LibraryDbContext>(options =>
                    options.UseNpgsql(effectiveConn, npgsql =>
                    {
                        npgsql.MigrationsAssembly(typeof(LibraryDbContext).Assembly.FullName);
                    }));
            });
        }
    }
}
