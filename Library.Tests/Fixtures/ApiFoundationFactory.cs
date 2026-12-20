using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Library.Tests.Fixtures;

/// <summary>
/// WebApplicationFactory configured for foundation tests using the live PostgreSQL
/// test database when ULMS_TEST_CONNECTION_STRING is provided.
/// </summary>
public sealed class ApiFoundationFactory : WebApplicationFactory<Program>
{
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
        builder.UseEnvironment(_environmentName);
        builder.ConfigureAppConfiguration((_, configBuilder) =>
        {
            var baseConn = Environment.GetEnvironmentVariable("ULMS_TEST_CONNECTION_STRING")
                           ?? Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
                           ?? string.Empty;

            var settings = new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = baseConn,
                ["Database:SeedOnStartup"] = "false",
                ["Jwt:Issuer"] = "HaramayaULMS.Test",
                ["Jwt:Audience"] = "HaramayaULMS.Test.Staff",
                ["Jwt:SecretKey"] = "ThisIsOnlyATestSigningKeyWithMoreThan32Chars!",
                ["Jwt:ExpirationMinutes"] = "30",
                ["Cors:AllowedOrigins:0"] = "http://localhost:5173",
                ["Swagger:Enabled"] = _environmentName == "Development" ? "true" : "false"
            };

            foreach (var kv in _overrides)
            {
                settings[kv.Key] = kv.Value;
            }

            configBuilder.AddInMemoryCollection(settings);
        });
    }
}
