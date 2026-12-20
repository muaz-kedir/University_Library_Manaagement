using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Library.Infrastructure.Data;

/// <summary>
/// Allows EF Core CLI tools (dotnet ef migrations/database) to construct LibraryDbContext
/// using an environment variable or local fallback without embedding credentials.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<LibraryDbContext>
{
    public LibraryDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? Environment.GetEnvironmentVariable("ULMS_CONNECTION_STRING")
            ?? "Host=localhost;Port=5434;Database=UniversityLibraryDB;Username=postgres;";

        var optionsBuilder = new DbContextOptionsBuilder<LibraryDbContext>();
        optionsBuilder.UseNpgsql(connectionString, npgsql =>
        {
            npgsql.MigrationsAssembly(typeof(LibraryDbContext).Assembly.FullName);
        });

        return new LibraryDbContext(optionsBuilder.Options);
    }
}
