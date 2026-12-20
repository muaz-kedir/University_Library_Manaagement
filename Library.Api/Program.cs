using Library.Application;
using Library.Infrastructure;
using Library.Infrastructure.Data;
using Library.Infrastructure.Data.Seed;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

var seedOnly = args.Contains("--seed-only", StringComparer.OrdinalIgnoreCase);
var seedOnStartup = app.Configuration.GetValue<bool>("Database:SeedOnStartup");
var connectionString = app.Configuration.GetConnectionString("DefaultConnection");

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

app.MapControllers();

app.Run();
