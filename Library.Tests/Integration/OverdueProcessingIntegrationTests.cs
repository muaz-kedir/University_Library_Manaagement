using Library.Application.Interfaces;
using Library.Domain.Entities;
using Library.Infrastructure.Data;
using Library.Infrastructure.Data.Seed;
using Library.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Library.Tests.Integration;

public sealed class OverdueProcessingIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlTestFixture _database = new();
    private readonly TestClock _clock = new();
    private int _loanItemId;

    private sealed class TestClock : IClock
    {
        public DateTime UtcNow { get; set; } = new(2028, 5, 10, 9, 0, 0, DateTimeKind.Utc);
        public TimeZoneInfo LibraryTimeZone { get; } = TimeZoneInfo.CreateCustomTimeZone("Test EAT", TimeSpan.FromHours(3), "EAT", "EAT");
        public DateOnly LibraryToday => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(UtcNow, LibraryTimeZone));
    }

    public async Task InitializeAsync()
    {
        await _database.InitializeAsync();
        await using var db = _database.CreateDbContext();
        await DatabaseSeeder.SeedAsync(db);
        var roleId = await db.Roles.Where(x => x.RoleName == "Assistant").Select(x => x.RoleId).SingleAsync();
        var category = await db.MemberCategories.FirstAsync();
        var staff = new StaffUser { FullName = "Overdue Assistant", Username = "overdue.assistant", Email = "overdue-staff@test.edu",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Overdue#Test123"), RoleId = roleId };
        var member = new Member { FullName = "Overdue Member", IdType = category.IdType, IdNumber = "OVERDUE-1",
            Email = "overdue-member@test.edu", Phone = "123", MemberCategoryId = category.MemberCategoryId };
        var resource = new Resource { Title = "Overdue Test Resource", ResourceTypeId = await db.ResourceTypes.Select(x => x.ResourceTypeId).FirstAsync(),
            SubjectCategoryId = await db.SubjectCategories.Select(x => x.SubjectCategoryId).FirstAsync(), PublicationYear = 2020 };
        var loan = new Loan { Member = member, CheckedOutByStaff = staff, CheckoutAt = _clock.UtcNow.AddDays(-30) };
        var item = new LoanItem { Loan = loan, Copy = new Copy { Resource = resource, Status = "Borrowed" },
            DueDate = _clock.LibraryToday.AddDays(-1), Status = "Active" };
        db.AddRange(staff, item);
        await db.SaveChangesAsync();
        _loanItemId = item.LoanItemId;
    }

    public Task DisposeAsync() => _database.DisposeAsync();

    private OverdueProcessingService Create(LibraryDbContext db) =>
        new(db, _clock, NullLogger<OverdueProcessingService>.Instance);

    [Fact]
    public async Task CreatesDayOneReminderAndDoesNotDuplicateOnRepeatedRun()
    {
        await using var db = _database.CreateDbContext();
        var service = Create(db);
        Assert.Equal(1, await service.ProcessAsync());
        Assert.Equal(0, await service.ProcessAsync());
        var item = await db.LoanItems.SingleAsync(x => x.LoanItemId == _loanItemId);
        Assert.Equal("Overdue", item.Status);
        var notification = await db.EmailNotifications.SingleAsync(x => x.LoanItemId == _loanItemId);
        Assert.Equal(_clock.LibraryToday, notification.ReminderDate);
        Assert.Equal("Pending", notification.Status);
        Assert.Equal(0, notification.AttemptCount);
    }

    [Fact]
    public async Task CreatesReminderOnDayFourButNotBetweenScheduleDays()
    {
        await using var db = _database.CreateDbContext();
        var service = Create(db);
        Assert.Equal(1, await service.ProcessAsync());
        _clock.UtcNow = _clock.UtcNow.AddDays(1);
        Assert.Equal(0, await service.ProcessAsync());
        _clock.UtcNow = _clock.UtcNow.AddDays(2);
        Assert.Equal(1, await service.ProcessAsync());
        Assert.Equal(2, await db.EmailNotifications.CountAsync(x => x.LoanItemId == _loanItemId));
    }

    [Fact]
    public async Task ClosedLoanItemDoesNotReceiveReminder()
    {
        await using (var db = _database.CreateDbContext())
        {
            var item = await db.LoanItems.SingleAsync(x => x.LoanItemId == _loanItemId);
            item.Status = "Closed";
            item.ReturnedAt = _clock.UtcNow;
            item.ReturnCondition = "Good";
            item.OverdueDays = 1;
            item.ReturnedBy = await db.StaffUsers.Select(x => x.StaffId).FirstAsync();
            await db.SaveChangesAsync();
        }
        await using var processingDb = _database.CreateDbContext();
        Assert.Equal(0, await Create(processingDb).ProcessAsync());
        Assert.Empty(await processingDb.EmailNotifications.ToListAsync());
    }
}
