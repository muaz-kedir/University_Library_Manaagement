using Library.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace Library.Tests.Integration;

/// <summary>
/// Provisions a fresh, isolated PostgreSQL database using EF Core migrations
/// for each test collection run and drops it cleanly on disposal.
/// Requires ULMS_TEST_CONNECTION_STRING (or ConnectionStrings__DefaultConnection).
/// </summary>
public sealed class PostgreSqlTestFixture : IAsyncLifetime
{
    private readonly string _databaseName = $"ulms_test_{Guid.NewGuid():N}";
    private string _adminConnectionString = string.Empty;

    public string ConnectionString { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        var baseConnStr =
            Environment.GetEnvironmentVariable("ULMS_TEST_CONNECTION_STRING")
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");

        if (string.IsNullOrWhiteSpace(baseConnStr))
        {
            throw new InvalidOperationException(
                "ULMS_TEST_CONNECTION_STRING (or ConnectionStrings__DefaultConnection) must be set to run PostgreSQL integration tests.");
        }

        var builder = new NpgsqlConnectionStringBuilder(baseConnStr)
        {
            Database = "postgres"
        };
        _adminConnectionString = builder.ConnectionString;

        builder.Database = _databaseName;
        ConnectionString = builder.ConnectionString;

        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();
    }

    public LibraryDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<LibraryDbContext>()
            .UseNpgsql(ConnectionString, npgsql =>
            {
                npgsql.MigrationsAssembly(typeof(LibraryDbContext).Assembly.FullName);
            })
            .Options;

        return new LibraryDbContext(options);
    }

    public async Task DisposeAsync()
    {
        if (string.IsNullOrWhiteSpace(_adminConnectionString))
        {
            return;
        }

        NpgsqlConnection.ClearAllPools();
        await using var conn = new NpgsqlConnection(_adminConnectionString);
        await conn.OpenAsync();
        await using (var terminateCmd = conn.CreateCommand())
        {
            terminateCmd.CommandText = $"""
                SELECT pg_terminate_backend(pid)
                FROM pg_stat_activity
                WHERE datname = '{_databaseName}' AND pid <> pg_backend_pid();
                """;
            await terminateCmd.ExecuteNonQueryAsync();
        }
        await using (var dropCmd = conn.CreateCommand())
        {
            dropCmd.CommandText = $"""DROP DATABASE IF EXISTS "{_databaseName}";""";
            await dropCmd.ExecuteNonQueryAsync();
        }
    }
}

[CollectionDefinition("PostgreSqlDatabase")]
public class PostgreSqlDatabaseCollection : ICollectionFixture<PostgreSqlTestFixture>
{
}
