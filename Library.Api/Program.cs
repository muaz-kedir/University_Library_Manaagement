using Library.Api.Data;
using Library.Api.Data.Seed;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (!string.IsNullOrWhiteSpace(connectionString))
{
    builder.Services.AddDbContext<LibraryDbContext>(options =>
        options.UseNpgsql(connectionString, npgsql =>
        {
            npgsql.MigrationsAssembly(typeof(LibraryDbContext).Assembly.FullName);
        }));
}

var app = builder.Build();

var seedOnly = args.Contains("--seed-only", StringComparer.OrdinalIgnoreCase);
var seedOnStartup = app.Configuration.GetValue<bool>("Database:SeedOnStartup");

if ((seedOnly || seedOnStartup) && !string.IsNullOrWhiteSpace(connectionString))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    await DatabaseSeeder.SeedAsync(db, app.Configuration, logger);

    if (seedOnly)
    {
        return;
    }
}

app.MapGet("/health", () => Results.Ok(new { status = "ok", database = "postgresql", phase = "database-foundation" }));

app.Run();
