using Library.Application.Interfaces;
using Library.Domain.Entities;
using Library.Infrastructure.Data;
using Library.Infrastructure.Data.Seed;
using Library.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Library.Tests.Integration;

public sealed class NotificationDeliveryIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlTestFixture _database = new();
    private readonly TestClock _clock = new();
    private int _member, _staff, _resource, _loanItem;

    private sealed class TestClock : IClock
    {
        public DateTime UtcNow { get; set; } = new(2028, 5, 10, 9, 0, 0, DateTimeKind.Utc);
        public TimeZoneInfo LibraryTimeZone { get; } = TimeZoneInfo.CreateCustomTimeZone("Test EAT", TimeSpan.FromHours(3), "EAT", "EAT");
        public DateOnly LibraryToday => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(UtcNow, LibraryTimeZone));
    }

    private sealed class FakeEmailSender : IEmailSender
    {
        private int _count;
        public int Count => Volatile.Read(ref _count);
        public bool Fail { get; set; }
        public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref _count);
            if (Fail) throw new InvalidOperationException("simulated SMTP failure");
            return Task.CompletedTask;
        }
    }

    public async Task InitializeAsync()
    {
        await _database.InitializeAsync();
        await using var db = _database.CreateDbContext();
        await DatabaseSeeder.SeedAsync(db);
        var roleId = await db.Roles.Where(x => x.RoleName == "Assistant").Select(x => x.RoleId).SingleAsync();
        var category = await db.MemberCategories.FirstAsync();
        var staff = new StaffUser { FullName = "Notification Assistant", Username = "notify.assistant", Email = "notify-staff@test.edu",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Notify#Test123"), RoleId = roleId };
        var member = new Member { FullName = "Notification Member", IdType = category.IdType, IdNumber = "NOTIFY-1",
            Email = "notify-member@test.edu", Phone = "123", MemberCategoryId = category.MemberCategoryId };
        var resource = new Resource { Title = "Notification Test Resource", ResourceTypeId = await db.ResourceTypes.Select(x => x.ResourceTypeId).FirstAsync(),
            SubjectCategoryId = await db.SubjectCategories.Select(x => x.SubjectCategoryId).FirstAsync(), PublicationYear = 2020 };
        var loan = new Loan { Member = member, CheckedOutByStaff = staff, CheckoutAt = _clock.UtcNow.AddDays(-20) };
        var item = new LoanItem { Loan = loan, Copy = new Copy { Resource = resource, Status = "Borrowed" },
            DueDate = _clock.LibraryToday.AddDays(-1), Status = "Overdue" };
        db.AddRange(staff, item);
        await db.SaveChangesAsync();
        (_member, _staff, _resource, _loanItem) = (member.MemberId, staff.StaffId, resource.ResourceId, item.LoanItemId);
    }

    public async Task DisposeAsync() => await _database.DisposeAsync();

    private async Task<int> AddPendingAsync()
    {
        await using var db = _database.CreateDbContext();
        var notification = new EmailNotification { MemberId = _member, LoanItemId = _loanItem,
            Type = "OverdueReminder", ReminderDate = _clock.LibraryToday, Status = "Pending", AttemptCount = 0, CreatedAt = _clock.UtcNow };
        db.EmailNotifications.Add(notification); await db.SaveChangesAsync(); return notification.EmailId;
    }

    private NotificationDeliveryService Create(LibraryDbContext db, FakeEmailSender sender) =>
        new(db, sender, _clock, NullLogger<NotificationDeliveryService>.Instance);

    [Fact]
    public async Task SuccessfulDeliveryIsPersistedAndNotSentAgain()
    {
        var id = await AddPendingAsync(); var sender = new FakeEmailSender();
        await using var db = _database.CreateDbContext(); var service = Create(db, sender);
        Assert.Equal(1, await service.ProcessPendingAsync());
        Assert.Equal(0, await service.ProcessPendingAsync());
        Assert.Equal(1, sender.Count);
        var row = await db.EmailNotifications.SingleAsync(x => x.EmailId == id);
        Assert.Equal("Sent", row.Status); Assert.Equal(1, row.AttemptCount); Assert.Equal(_clock.UtcNow, row.SentAt);
    }

    [Fact]
    public async Task FailedDeliveryIsRetriedAndStopsAfterThreeTotalAttempts()
    {
        var id = await AddPendingAsync(); var sender = new FakeEmailSender { Fail = true };
        await using var db = _database.CreateDbContext(); var service = Create(db, sender);
        Assert.Equal(1, await service.ProcessPendingAsync());
        Assert.Equal(1, await service.ProcessPendingAsync());
        Assert.Equal(1, await service.ProcessPendingAsync());
        Assert.Equal(0, await service.ProcessPendingAsync());
        Assert.Equal(3, sender.Count);
        var row = await db.EmailNotifications.SingleAsync(x => x.EmailId == id);
        Assert.Equal("Failed", row.Status); Assert.Equal(3, row.AttemptCount); Assert.NotNull(row.LastError);
    }

    [Fact]
    public async Task ClosedLoanReminderIsSuppressedWithoutSmtpAttempt()
    {
        var id = await AddPendingAsync();
        await using (var db = _database.CreateDbContext())
        {
            var item = await db.LoanItems.SingleAsync(x => x.LoanItemId == _loanItem);
            item.Status = "Closed"; item.ReturnedAt = _clock.UtcNow; item.ReturnCondition = "Good"; item.OverdueDays = 1;
            item.ReturnedBy = _staff;
            await db.SaveChangesAsync();
        }
        var sender = new FakeEmailSender();
        await using var deliveryDb = _database.CreateDbContext();
        Assert.Equal(1, await Create(deliveryDb, sender).ProcessPendingAsync());
        Assert.Equal(0, sender.Count);
        var row = await deliveryDb.EmailNotifications.SingleAsync(x => x.EmailId == id);
        Assert.Equal("Failed", row.Status); Assert.Equal(0, row.AttemptCount); Assert.Contains("no longer overdue", row.LastError);
    }

    [Fact]
    public async Task ConcurrentWorkersDoNotSendSamePendingRowTwice()
    {
        await AddPendingAsync(); var sender = new FakeEmailSender();
        await using var firstDb = _database.CreateDbContext(); await using var secondDb = _database.CreateDbContext();
        var first = Create(firstDb, sender); var second = Create(secondDb, sender);
        var counts = await Task.WhenAll(first.ProcessPendingAsync(), second.ProcessPendingAsync());
        Assert.Equal(1, counts.Sum()); Assert.Equal(1, sender.Count);
    }
}
