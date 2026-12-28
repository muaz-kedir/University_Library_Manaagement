using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Library.Application.Common;
using Library.Application.DTOs.Auth;
using Library.Application.DTOs.Overdue;
using Library.Application.Interfaces;
using Library.Domain.Entities;
using Library.Infrastructure.Data;
using Library.Infrastructure.Data.Seed;
using Library.Infrastructure.Services;
using Library.Tests.Fixtures;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Library.Tests.Integration;

public sealed class OverdueProcessingIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlTestFixture _database = new();
    private readonly TestClock _clock = new();
    private int _loanItemId, _staffId, _categoryA, _categoryB, _resourceId, _memberB;

    private sealed class TestClock : IClock
    {
        public DateTime UtcNow { get; set; } = DateTime.UtcNow;
        public TimeZoneInfo LibraryTimeZone { get; } = TimeZoneInfo.CreateCustomTimeZone("Test EAT", TimeSpan.FromHours(3), "EAT", "EAT");
        public DateOnly LibraryToday => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(UtcNow, LibraryTimeZone));
    }

    public async Task InitializeAsync()
    {
        await _database.InitializeAsync();
        await using var db = _database.CreateDbContext();
        await DatabaseSeeder.SeedAsync(db);
        var roleId = await db.Roles.Where(x => x.RoleName == "Assistant").Select(x => x.RoleId).SingleAsync();
        var categories = await db.MemberCategories.OrderBy(x => x.MemberCategoryId).Take(2).ToListAsync();
        (_categoryA, _categoryB) = (categories[0].MemberCategoryId, categories[1].MemberCategoryId);
        var staff = new StaffUser { FullName = "Overdue Assistant", Username = "overdue.assistant", Email = "overdue-staff@test.edu", PasswordHash = BCrypt.Net.BCrypt.HashPassword("Overdue#Test123"), RoleId = roleId };
        var member = new Member { FullName = "Overdue Member", IdType = categories[0].IdType, IdNumber = "OVERDUE-1", Email = "overdue-member@test.edu", Phone = "123", MemberCategoryId = _categoryA };
        var memberB = new Member { FullName = "Overdue Member B", IdType = categories[1].IdType, IdNumber = "OVERDUE-2", Email = "overdue-b@test.edu", Phone = "456", MemberCategoryId = _categoryB };
        var resource = new Resource { Title = "Overdue Test Resource", ResourceTypeId = await db.ResourceTypes.Select(x => x.ResourceTypeId).FirstAsync(), SubjectCategoryId = await db.SubjectCategories.Select(x => x.SubjectCategoryId).FirstAsync(), PublicationYear = 2020 };
        var loan = new Loan { Member = member, CheckedOutByStaff = staff, CheckoutAt = _clock.UtcNow.AddDays(-30) };
        var item = new LoanItem { Loan = loan, Copy = new Copy { Resource = resource, Status = "Borrowed" }, DueDate = _clock.LibraryToday.AddDays(-1), Status = "Active" };
        db.AddRange(staff, memberB, item);
        await db.SaveChangesAsync();
        _loanItemId = item.LoanItemId;
        _staffId = staff.StaffId;
        _resourceId = resource.ResourceId;
        _memberB = memberB.MemberId;
    }

    public Task DisposeAsync() => _database.DisposeAsync();

    private OverdueProcessingService Create(LibraryDbContext db) =>
        new(db, _clock, NullLogger<OverdueProcessingService>.Instance);

    [Fact]
    public async Task CreatesDayOneReminderAndDoesNotDuplicateOnRepeatedOrConcurrentRuns()
    {
        await using var db1 = _database.CreateDbContext();
        await using var db2 = _database.CreateDbContext();
        var counts = await Task.WhenAll(Create(db1).ProcessAsync(), Create(db2).ProcessAsync());
        Assert.Equal(1, counts.Sum());
        Assert.Equal(0, await Create(db1).ProcessAsync());

        var item = await db1.LoanItems.AsNoTracking().SingleAsync(x => x.LoanItemId == _loanItemId);
        Assert.Equal("Overdue", item.Status);
        var notification = await db1.EmailNotifications.AsNoTracking().SingleAsync(x => x.LoanItemId == _loanItemId);
        Assert.Equal(_clock.LibraryToday, notification.ReminderDate);
        Assert.Equal("Pending", notification.Status);
        Assert.Equal(0, notification.AttemptCount);
    }

    [Fact]
    public async Task CreatesReminderOnDaysOneFourAndSevenOnly()
    {
        await using var db = _database.CreateDbContext();
        var service = Create(db);
        Assert.Equal(1, await service.ProcessAsync()); // Day 1
        _clock.UtcNow = _clock.UtcNow.AddDays(1);
        Assert.Equal(0, await service.ProcessAsync()); // Day 2
        _clock.UtcNow = _clock.UtcNow.AddDays(1);
        Assert.Equal(0, await service.ProcessAsync()); // Day 3
        _clock.UtcNow = _clock.UtcNow.AddDays(1);
        Assert.Equal(1, await service.ProcessAsync()); // Day 4
        _clock.UtcNow = _clock.UtcNow.AddDays(2);
        Assert.Equal(0, await service.ProcessAsync()); // Day 6
        _clock.UtcNow = _clock.UtcNow.AddDays(1);
        Assert.Equal(1, await service.ProcessAsync()); // Day 7
        Assert.Equal(3, await db.EmailNotifications.CountAsync(x => x.LoanItemId == _loanItemId));
    }

    [Theory]
    [InlineData("Good")]
    [InlineData("Lost/Missing")]
    public async Task ClosedLoanItemDoesNotReceiveReminder(string condition)
    {
        await using (var db = _database.CreateDbContext())
        {
            var item = await db.LoanItems.SingleAsync(x => x.LoanItemId == _loanItemId);
            item.Status = "Closed";
            item.ReturnedAt = _clock.UtcNow;
            item.ReturnCondition = condition;
            item.ReturnNote = condition == "Good" ? null : "Lost during inventory";
            item.OverdueDays = 1;
            item.ReturnedBy = _staffId;
            await db.SaveChangesAsync();
        }
        await using var processingDb = _database.CreateDbContext();
        Assert.Equal(0, await Create(processingDb).ProcessAsync());
        Assert.Empty(await processingDb.EmailNotifications.ToListAsync());
    }

    [Fact]
    public async Task OverdueEndpointEnforcesAuthFiltersByCategorySortsAndOmitsPrivateFields()
    {
        await using (var db = _database.CreateDbContext())
        {
            var loanB = new Loan { MemberId = _memberB, CheckedOutBy = _staffId, CheckoutAt = _clock.UtcNow.AddDays(-25) };
            var itemB = new LoanItem { Loan = loanB, Copy = new Copy { ResourceId = _resourceId, Status = "Borrowed" }, DueDate = _clock.LibraryToday.AddDays(-5), Status = "Overdue" };
            var currentLoan = new Loan { MemberId = _memberB, CheckedOutBy = _staffId, CheckoutAt = _clock.UtcNow.AddDays(-1) };
            var notOverdue = new LoanItem { Loan = currentLoan, Copy = new Copy { ResourceId = _resourceId, Status = "Borrowed" }, DueDate = _clock.LibraryToday.AddDays(7), Status = "Active" };
            db.LoanItems.AddRange(itemB, notOverdue);
            await db.SaveChangesAsync();
        }

        await using var root = new ApiFoundationFactory("Development", new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = _database.ConnectionString
        });
        await using var host = root.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IClock>();
            services.AddSingleton<IClock>(_clock);
        }));

        using var anon = host.CreateClient();
        using var unauth = await anon.GetAsync("/api/v1/overdue");
        Assert.Equal(HttpStatusCode.Unauthorized, unauth.StatusCode);

        using var client = host.CreateClient();
        using var login = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto { Username = "overdue.assistant", Password = "Overdue#Test123" });
        var token = (await login.Content.ReadFromJsonAsync<LoginResponseDto>())!.AccessToken;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var descResp = await client.GetAsync("/api/v1/overdue?sortBy=overdueDays&sortDirection=desc");
        Assert.Equal(HttpStatusCode.OK, descResp.StatusCode);
        var rawJson = await descResp.Content.ReadAsStringAsync();
        Assert.DoesNotContain("overdue-b@test.edu", rawJson);
        Assert.DoesNotContain("\"phone\"", rawJson);

        var desc = await descResp.Content.ReadFromJsonAsync<PagedResult<OverdueLoanItemDto>>();
        Assert.Equal(2, desc!.TotalCount);
        Assert.Equal(5, desc.Items[0].OverdueDays);
        Assert.Equal(1, desc.Items[1].OverdueDays);

        using var ascResp = await client.GetAsync("/api/v1/overdue?sortBy=overdueDays&sortDirection=asc");
        var asc = await ascResp.Content.ReadFromJsonAsync<PagedResult<OverdueLoanItemDto>>();
        Assert.Equal(1, asc!.Items[0].OverdueDays);

        using var filteredResp = await client.GetAsync($"/api/v1/overdue?memberCategoryId={_categoryB}");
        var filtered = await filteredResp.Content.ReadFromJsonAsync<PagedResult<OverdueLoanItemDto>>();
        Assert.Single(filtered!.Items);
        Assert.Equal(_categoryB, filtered.Items[0].MemberCategoryId);

        using var emptyResp = await client.GetAsync("/api/v1/overdue?memberCategoryId=99999");
        var empty = await emptyResp.Content.ReadFromJsonAsync<PagedResult<OverdueLoanItemDto>>();
        Assert.Empty(empty!.Items);
        Assert.Equal(0, empty.TotalCount);
    }
}
