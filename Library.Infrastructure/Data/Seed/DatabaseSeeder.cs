using Library.Domain.Constants;
using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Library.Infrastructure.Data.Seed;

/// <summary>
/// Idempotent database initializer for foundational lookup records and optional
/// configuration-driven Manager bootstrap. Never hardcodes credentials.
/// </summary>
public static class DatabaseSeeder
{
    private static readonly string[] DefaultRoles =
    [
        DomainConstants.RoleNames.Manager,
        DomainConstants.RoleNames.Assistant
    ];

    private static readonly string[] DefaultResourceTypes =
    [
        "Book",
        "Journal",
        "Thesis",
        "Reference"
    ];

    private static readonly string[] DefaultSubjectCategories =
    [
        "Agriculture",
        "Computer Science",
        "Economics",
        "Environmental Studies",
        "Engineering",
        "Health Sciences",
        "Natural Sciences",
        "Social Sciences"
    ];

    private static readonly (string Name, string IdType, int MaxLoans, int LoanDurationDays, int MaxRenewals, bool RenewalAllowed)[] DefaultMemberCategories =
    [
        ("Students", DomainConstants.IdTypes.University, 4, 14, 1, true),
        ("Academic Staff", DomainConstants.IdTypes.University, 8, 30, 2, true),
        ("Administrative Staff", DomainConstants.IdTypes.University, 4, 21, 1, true),
        ("Researchers", DomainConstants.IdTypes.National, 6, 30, 2, true),
        ("Visiting Scholars", DomainConstants.IdTypes.National, 5, 21, 1, true),
        ("External Members", DomainConstants.IdTypes.National, 2, 14, 0, false)
    ];

    public static async Task SeedAsync(
        LibraryDbContext db,
        IConfiguration? configuration = null,
        ILogger? logger = null,
        CancellationToken cancellationToken = default)
    {
        await SeedRolesAsync(db, cancellationToken);
        await SeedResourceTypesAsync(db, cancellationToken);
        await SeedSubjectCategoriesAsync(db, cancellationToken);
        await SeedMemberCategoriesAsync(db, cancellationToken);
        await SeedLibrarySettingsAsync(db, cancellationToken);

        if (configuration is not null)
        {
            await SeedBootstrapManagerIfConfiguredAsync(db, configuration, logger, cancellationToken);
        }
    }

    private static async Task SeedRolesAsync(LibraryDbContext db, CancellationToken ct)
    {
        var existing = await db.Roles
            .Select(r => r.RoleName)
            .ToListAsync(ct);

        var toAdd = DefaultRoles
            .Where(name => !existing.Contains(name, StringComparer.OrdinalIgnoreCase))
            .Select(name => new Role { RoleName = name })
            .ToList();

        if (toAdd.Count > 0)
        {
            db.Roles.AddRange(toAdd);
            await db.SaveChangesAsync(ct);
        }
    }

    private static async Task SeedResourceTypesAsync(LibraryDbContext db, CancellationToken ct)
    {
        var existing = await db.ResourceTypes
            .Select(rt => rt.TypeName)
            .ToListAsync(ct);

        var toAdd = DefaultResourceTypes
            .Where(name => !existing.Contains(name, StringComparer.OrdinalIgnoreCase))
            .Select(name => new ResourceType { TypeName = name, IsActive = true })
            .ToList();

        if (toAdd.Count > 0)
        {
            db.ResourceTypes.AddRange(toAdd);
            await db.SaveChangesAsync(ct);
        }
    }

    private static async Task SeedSubjectCategoriesAsync(LibraryDbContext db, CancellationToken ct)
    {
        var existing = await db.SubjectCategories
            .Select(sc => sc.SubjectName)
            .ToListAsync(ct);

        var toAdd = DefaultSubjectCategories
            .Where(name => !existing.Contains(name, StringComparer.OrdinalIgnoreCase))
            .Select(name => new SubjectCategory { SubjectName = name, IsActive = true })
            .ToList();

        if (toAdd.Count > 0)
        {
            db.SubjectCategories.AddRange(toAdd);
            await db.SaveChangesAsync(ct);
        }
    }

    private static async Task SeedMemberCategoriesAsync(LibraryDbContext db, CancellationToken ct)
    {
        var existing = await db.MemberCategories
            .Select(mc => mc.CategoryName)
            .ToListAsync(ct);

        var toAdd = DefaultMemberCategories
            .Where(c => !existing.Contains(c.Name, StringComparer.OrdinalIgnoreCase))
            .Select(c => new MemberCategory
            {
                CategoryName = c.Name,
                IdType = c.IdType,
                MaxLoans = c.MaxLoans,
                LoanDurationDays = c.LoanDurationDays,
                MaxRenewals = c.MaxRenewals,
                RenewalAllowed = c.RenewalAllowed
            })
            .ToList();

        if (toAdd.Count > 0)
        {
            db.MemberCategories.AddRange(toAdd);
            await db.SaveChangesAsync(ct);
        }
    }

    private static async Task SeedLibrarySettingsAsync(LibraryDbContext db, CancellationToken ct)
    {
        var exists = await db.LibrarySettings
            .AnyAsync(ls => ls.SettingId == DomainConstants.SingletonSettingId, ct);

        if (!exists)
        {
            db.LibrarySettings.Add(new LibrarySettings
            {
                SettingId = DomainConstants.SingletonSettingId,
                CollectionPeriodHours = DomainConstants.DefaultCollectionPeriodHours,
                UpdatedBy = null,
                UpdatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync(ct);
        }
    }

    /// <summary>
    /// Creates an initial Manager account ONLY when all four BootstrapManager settings
    /// are supplied via environment variables or dotnet user-secrets AND no active
    /// Manager account already exists.
    /// </summary>
    private static async Task SeedBootstrapManagerIfConfiguredAsync(
        LibraryDbContext db,
        IConfiguration configuration,
        ILogger? logger,
        CancellationToken ct)
    {
        var section = configuration.GetSection("BootstrapManager");
        var fullName = section["FullName"];
        var username = section["Username"];
        var email = section["Email"];
        var password = section["Password"];

        if (string.IsNullOrWhiteSpace(username) && string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(fullName) ||
            string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            logger?.LogWarning("BootstrapManager configuration is incomplete; skipping initial Manager account creation.");
            return;
        }

        var managerRole = await db.Roles
            .FirstOrDefaultAsync(r => r.RoleName == DomainConstants.RoleNames.Manager, ct);

        if (managerRole is null)
        {
            throw new InvalidOperationException("Manager role must exist before bootstrapping a Manager account.");
        }

        var hasActiveManager = await db.StaffUsers
            .AnyAsync(s => s.RoleId == managerRole.RoleId && s.AccountStatus == DomainConstants.AccountStatuses.Active, ct);

        if (hasActiveManager)
        {
            logger?.LogInformation("An active Manager account already exists; skipping BootstrapManager creation.");
            return;
        }

        var usernameExists = await db.StaffUsers
            .AnyAsync(s => s.Username == username, ct);

        if (usernameExists)
        {
            logger?.LogWarning("BootstrapManager username '{Username}' already exists; skipping.", username);
            return;
        }

        db.StaffUsers.Add(new StaffUser
        {
            FullName = fullName.Trim(),
            Username = username.Trim(),
            Email = email.Trim(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            RoleId = managerRole.RoleId,
            AccountStatus = DomainConstants.AccountStatuses.Active,
            CreatedAt = DateTime.UtcNow
        });

        await db.SaveChangesAsync(ct);
        logger?.LogInformation("Bootstrap Manager account '{Username}' created securely using BCrypt.", username);
    }
}
