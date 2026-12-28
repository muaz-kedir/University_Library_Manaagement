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
    private int _member, _otherMember, _staff, _resource, _loanItem;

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
        public Exception? ExceptionToThrow { get; set; }
        public EmailMessage? LastMessage { get; private set; }
        public Func<EmailMessage, CancellationToken, Task>? OnSend { get; set; }

        public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref _count);
            LastMessage = message;
            if (OnSend is not null)
                await OnSend(message, cancellationToken);
            if (ExceptionToThrow is not null)
                throw ExceptionToThrow;
            if (Fail)
                throw new InvalidOperationException("simulated SMTP failure with secret-token");
        }
    }

    public async Task InitializeAsync()
    {
        await _database.InitializeAsync();
        await using var db = _database.CreateDbContext();
        await DatabaseSeeder.SeedAsync(db);
        var roleId = await db.Roles.Where(x => x.RoleName == "Assistant").Select(x => x.RoleId).SingleAsync();
        var category = await db.MemberCategories.FirstAsync();
        var staff = new StaffUser
        {
            FullName = "Notification Assistant",
            Username = "notify.assistant",
            Email = "notify-staff@test.edu",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Notify#Test123"),
            RoleId = roleId
        };
        var member = new Member { FullName = "Notification Member", IdType = category.IdType, IdNumber = "NOTIFY-1", Email = "notify-member@test.edu", Phone = "123", MemberCategoryId = category.MemberCategoryId };
        var other = new Member { FullName = "Other Member", IdType = category.IdType, IdNumber = "NOTIFY-2", Email = "other@test.edu", Phone = "456", MemberCategoryId = category.MemberCategoryId };
        var resource = new Resource
        {
            Title = "Notification Test Resource",
            ResourceTypeId = await db.ResourceTypes.Select(x => x.ResourceTypeId).FirstAsync(),
            SubjectCategoryId = await db.SubjectCategories.Select(x => x.SubjectCategoryId).FirstAsync(),
            PublicationYear = 2020
        };
        var loan = new Loan { Member = member, CheckedOutByStaff = staff, CheckoutAt = _clock.UtcNow.AddDays(-20) };
        var item = new LoanItem { Loan = loan, Copy = new Copy { Resource = resource, Status = "Borrowed" }, DueDate = _clock.LibraryToday.AddDays(-1), Status = "Overdue" };
        db.AddRange(staff, other, item);
        await db.SaveChangesAsync();
        (_member, _otherMember, _staff, _resource, _loanItem) = (member.MemberId, other.MemberId, staff.StaffId, resource.ResourceId, item.LoanItemId);
    }

    public async Task DisposeAsync() => await _database.DisposeAsync();

    private async Task<int> AddPendingOverdueAsync(int? memberId = null, DateOnly? reminderDate = null)
    {
        await using var db = _database.CreateDbContext();
        var notification = new EmailNotification
        {
            MemberId = memberId ?? _member,
            LoanItemId = _loanItem,
            Type = "OverdueReminder",
            ReminderDate = reminderDate ?? _clock.LibraryToday,
            Status = "Pending",
            AttemptCount = 0,
            CreatedAt = _clock.UtcNow
        };
        db.EmailNotifications.Add(notification);
        await db.SaveChangesAsync();
        return notification.EmailId;
    }

    private NotificationDeliveryService Create(LibraryDbContext db, FakeEmailSender sender) =>
        new(db, sender, _clock, NullLogger<NotificationDeliveryService>.Instance);

    [Fact]
    public async Task SuccessfulDeliveryIsPersistedAndNotSentAgain()
    {
        var id = await AddPendingOverdueAsync();
        var sender = new FakeEmailSender();
        await using var db = _database.CreateDbContext();
        var service = Create(db, sender);

        Assert.Equal(1, await service.ProcessPendingAsync());
        Assert.Equal(0, await service.ProcessPendingAsync());
        Assert.Equal(1, sender.Count);

        var row = await db.EmailNotifications.AsNoTracking().SingleAsync(x => x.EmailId == id);
        Assert.Equal("Sent", row.Status);
        Assert.Equal(1, row.AttemptCount);
        Assert.Equal(_clock.UtcNow, row.SentAt);
        Assert.Null(row.LastError);
    }

    [Fact]
    public async Task SmtpSendExecutesOutsideAllDatabaseRowLocks()
    {
        var emailId = await AddPendingOverdueAsync();
        var rowLocksAvailable = false;
        var sender = new FakeEmailSender
        {
            OnSend = async (_, ct) =>
            {
                await using var probeDb = _database.CreateDbContext();
                await using var tx = await probeDb.Database.BeginTransactionAsync(ct);
                // NOWAIT throws 55P03 if NotificationDeliveryService is still holding any FOR UPDATE lock.
                await probeDb.Database.ExecuteSqlRawAsync("""SELECT "MemberId" FROM public."Members" WHERE "MemberId" = {0} FOR UPDATE NOWAIT""", [_member], ct);
                await probeDb.Database.ExecuteSqlRawAsync("""SELECT "LoanItemId" FROM public."LoanItems" WHERE "LoanItemId" = {0} FOR UPDATE NOWAIT""", [_loanItem], ct);
                await probeDb.Database.ExecuteSqlRawAsync("""SELECT "EmailId" FROM public."EmailNotifications" WHERE "EmailId" = {0} FOR UPDATE NOWAIT""", [emailId], ct);
                await tx.RollbackAsync(ct);
                rowLocksAvailable = true;
            }
        };

        await using var db = _database.CreateDbContext();
        Assert.Equal(1, await Create(db, sender).ProcessPendingAsync());
        Assert.True(rowLocksAvailable);
    }

    [Fact]
    public async Task HoldAvailableAndHoldExpiredDeliverSuccessfullyWithLocalDeadline()
    {
        int holdAvailId, holdExpiredId;
        await using (var db = _database.CreateDbContext())
        {
            var copy = new Copy { ResourceId = _resource, Status = "Reserved" };
            var allocated = new Reservation
            {
                ResourceId = _resource,
                MemberId = _member,
                CreatedBy = _staff,
                CreatedAt = _clock.UtcNow.AddHours(-2),
                Status = "Allocated",
                AllocatedCopy = copy,
                AllocatedAt = _clock.UtcNow.AddHours(-1),
                CollectionDeadline = _clock.UtcNow.AddHours(24)
            };
            var expired = new Reservation
            {
                ResourceId = _resource,
                MemberId = _otherMember,
                CreatedBy = _staff,
                CreatedAt = _clock.UtcNow.AddDays(-2),
                Status = "Expired",
                ClosedAt = _clock.UtcNow.AddHours(-1)
            };
            db.AddRange(allocated, expired);
            await db.SaveChangesAsync();

            var n1 = new EmailNotification { MemberId = _member, ReservationId = allocated.ReservationId, Type = "HoldAvailable", Status = "Pending", AttemptCount = 0, CreatedAt = _clock.UtcNow };
            var n2 = new EmailNotification { MemberId = _otherMember, ReservationId = expired.ReservationId, Type = "HoldExpired", Status = "Pending", AttemptCount = 0, CreatedAt = _clock.UtcNow };
            db.AddRange(n1, n2);
            await db.SaveChangesAsync();
            holdAvailId = n1.EmailId;
            holdExpiredId = n2.EmailId;
        }

        var sentBodies = new List<string>();
        var sender = new FakeEmailSender
        {
            OnSend = (msg, _) =>
            {
                sentBodies.Add(msg.BodyText);
                return Task.CompletedTask;
            }
        };
        await using var deliveryDb = _database.CreateDbContext();
        Assert.Equal(2, await Create(deliveryDb, sender).ProcessPendingAsync());
        Assert.Contains(sentBodies, b => b.Contains("EAT"));
        Assert.Contains(sentBodies, b => b.Contains("has expired"));
        Assert.Equal("Sent", (await deliveryDb.EmailNotifications.AsNoTracking().SingleAsync(x => x.EmailId == holdAvailId)).Status);
        Assert.Equal("Sent", (await deliveryDb.EmailNotifications.AsNoTracking().SingleAsync(x => x.EmailId == holdExpiredId)).Status);
    }

    [Fact]
    public async Task FailedDeliveryIsRetriedAndStopsAfterThreeTotalAttemptsWithoutLeakingSecrets()
    {
        var id = await AddPendingOverdueAsync();
        var sender = new FakeEmailSender { Fail = true };
        await using var db = _database.CreateDbContext();
        var service = Create(db, sender);

        Assert.Equal(1, await service.ProcessPendingAsync());
        var afterFirst = await db.EmailNotifications.AsNoTracking().SingleAsync(x => x.EmailId == id);
        Assert.Equal("Pending", afterFirst.Status);
        Assert.Null(afterFirst.SentAt);

        Assert.Equal(1, await service.ProcessPendingAsync());
        Assert.Equal(1, await service.ProcessPendingAsync());
        Assert.Equal(0, await service.ProcessPendingAsync());
        Assert.Equal(3, sender.Count);

        var row = await db.EmailNotifications.AsNoTracking().SingleAsync(x => x.EmailId == id);
        Assert.Equal("Failed", row.Status);
        Assert.Equal(3, row.AttemptCount);
        Assert.Null(row.SentAt);
        Assert.NotNull(row.LastError);
        Assert.DoesNotContain("secret-token", row.LastError);
    }

    [Fact]
    public async Task ClosedRenewedLostMissingAndMismatchedMemberNotificationsAreSuppressed()
    {
        var mismatchId = await AddPendingOverdueAsync(memberId: _otherMember, reminderDate: _clock.LibraryToday.AddDays(-1));
        var closedId = await AddPendingOverdueAsync();
        await using (var db = _database.CreateDbContext())
        {
            var item = await db.LoanItems.SingleAsync(x => x.LoanItemId == _loanItem);
            item.Status = "Closed";
            item.ReturnedAt = _clock.UtcNow;
            item.ReturnCondition = "Lost/Missing";
            item.ReturnNote = "Reported lost";
            item.OverdueDays = 1;
            item.ReturnedBy = _staff;
            await db.SaveChangesAsync();
        }

        var sender = new FakeEmailSender();
        await using var deliveryDb = _database.CreateDbContext();
        Assert.Equal(0, await Create(deliveryDb, sender).ProcessPendingAsync());
        Assert.Equal(0, sender.Count);

        var mismatch = await deliveryDb.EmailNotifications.AsNoTracking().SingleAsync(x => x.EmailId == mismatchId);
        var closed = await deliveryDb.EmailNotifications.AsNoTracking().SingleAsync(x => x.EmailId == closedId);
        Assert.Equal("Failed", mismatch.Status);
        Assert.Contains("member does not match", mismatch.LastError);
        Assert.Equal("Failed", closed.Status);
        Assert.Equal(0, closed.AttemptCount);
        Assert.Contains("no longer overdue", closed.LastError);
    }

    [Fact]
    public async Task RenewedLoanItemNotificationIsSuppressedAndValidItemStillDelivers()
    {
        var suppressedId = await AddPendingOverdueAsync();
        int validEmailId;
        await using (var db = _database.CreateDbContext())
        {
            // Renew original loan so DueDate is now in the future.
            var item = await db.LoanItems.SingleAsync(x => x.LoanItemId == _loanItem);
            item.DueDate = _clock.LibraryToday.AddDays(10);
            item.Status = "Active";

            // Add a second valid overdue item + notification.
            var copy2 = new Copy { ResourceId = _resource, Status = "Borrowed" };
            var loan2 = new Loan { MemberId = _member, CheckedOutBy = _staff, CheckoutAt = _clock.UtcNow.AddDays(-20) };
            var item2 = new LoanItem { Loan = loan2, Copy = copy2, DueDate = _clock.LibraryToday.AddDays(-2), Status = "Overdue" };
            db.LoanItems.Add(item2);
            await db.SaveChangesAsync();

            var validEmail = new EmailNotification { MemberId = _member, LoanItemId = item2.LoanItemId, Type = "OverdueReminder", ReminderDate = _clock.LibraryToday, Status = "Pending", AttemptCount = 0, CreatedAt = _clock.UtcNow };
            db.EmailNotifications.Add(validEmail);
            await db.SaveChangesAsync();
            validEmailId = validEmail.EmailId;
        }

        var sender = new FakeEmailSender();
        await using var deliveryDb = _database.CreateDbContext();
        Assert.Equal(1, await Create(deliveryDb, sender).ProcessPendingAsync());
        Assert.Equal(1, sender.Count);
        Assert.Equal("Failed", (await deliveryDb.EmailNotifications.AsNoTracking().SingleAsync(x => x.EmailId == suppressedId)).Status);
        Assert.Equal("Sent", (await deliveryDb.EmailNotifications.AsNoTracking().SingleAsync(x => x.EmailId == validEmailId)).Status);
    }

    [Fact]
    public async Task ConcurrentWorkersDoNotSendSamePendingRowTwice()
    {
        await AddPendingOverdueAsync();
        var enteredSend = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseSend = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var sender = new FakeEmailSender
        {
            OnSend = async (_, _) =>
            {
                enteredSend.TrySetResult();
                await releaseSend.Task;
            }
        };

        await using var firstDb = _database.CreateDbContext();
        await using var secondDb = _database.CreateDbContext();
        var firstTask = Create(firstDb, sender).ProcessPendingAsync();
        await enteredSend.Task;

        // Second worker must skip immediately via pg_try_advisory_lock without blocking or sending.
        var secondCount = await Create(secondDb, sender).ProcessPendingAsync();
        Assert.Equal(0, secondCount);

        releaseSend.TrySetResult();
        var firstCount = await firstTask;
        Assert.Equal(1, firstCount);
        Assert.Equal(1, sender.Count);
    }

    [Fact]
    public async Task CancellationBeforeSendLeavesNotificationPending()
    {
        var id = await AddPendingOverdueAsync();
        using var cts = new CancellationTokenSource();
        var sender = new FakeEmailSender
        {
            OnSend = (_, ct) =>
            {
                cts.Cancel();
                return Task.FromCanceled(cts.Token);
            }
        };

        await using var db = _database.CreateDbContext();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Create(db, sender).ProcessPendingAsync(cts.Token));

        await using var verify = _database.CreateDbContext();
        var row = await verify.EmailNotifications.AsNoTracking().SingleAsync(x => x.EmailId == id);
        Assert.Equal("Pending", row.Status);
        Assert.Equal(0, row.AttemptCount);
    }
}
