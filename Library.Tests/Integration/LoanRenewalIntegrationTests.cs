using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Library.Application.Common;
using Library.Application.DTOs.Auth;
using Library.Application.DTOs.Renewals;
using Library.Application.Interfaces;
using Library.Domain.Entities;
using Library.Infrastructure.Data;
using Library.Infrastructure.Data.Seed;
using Library.Tests.Fixtures;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace Library.Tests.Integration;

public sealed class LoanRenewalIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlTestFixture _database = new();
    private readonly TestClock _clock = new();
    private ApiFoundationFactory _root = null!;
    private WebApplicationFactory<Program> _host = null!;
    private string _assistantToken = null!, _managerToken = null!;
    private int _assistant, _manager, _loan, _item, _sibling, _borrower, _other, _category, _resource, _otherResource;
    private static readonly DateTime DecisionTime = new(2028, 12, 17, 22, 30, 0, DateTimeKind.Utc);
    private static readonly DateOnly Due = new(2028, 12, 18);
    private string Route => $"/api/v1/loans/{_loan}/renewals";

    private sealed class TestClock : IClock
    {
        public DateTime UtcNow { get; set; } = DateTime.UtcNow;
        public TimeZoneInfo LibraryTimeZone { get; } = TimeZoneInfo.CreateCustomTimeZone("Test EAT", TimeSpan.FromHours(3), "EAT", "EAT");
        public DateOnly LibraryToday => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(UtcNow, LibraryTimeZone));
    }

    public async Task InitializeAsync()
    {
        await _database.InitializeAsync();
        _root = new ApiFoundationFactory("Development", new Dictionary<string, string?>
        { ["ConnectionStrings:DefaultConnection"] = _database.ConnectionString });
        _host = _root.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IClock>();
            services.AddSingleton<IClock>(_clock);
        }));
        await using var db = _database.CreateDbContext();
        await DatabaseSeeder.SeedAsync(db);
        var roles = await db.Roles.ToDictionaryAsync(x => x.RoleName, x => x.RoleId);
        var password = BCrypt.Net.BCrypt.HashPassword("Renewal#Test123");
        var assistant = new StaffUser { FullName = "Assistant", Username = "renew.asst", Email = "asst@test.edu", PasswordHash = password, RoleId = roles["Assistant"] };
        var manager = new StaffUser { FullName = "Manager", Username = "renew.mgr", Email = "mgr@test.edu", PasswordHash = password, RoleId = roles["Manager"] };
        var category = new MemberCategory { CategoryName = "Renewal Test", IdType = "University", MaxLoans = 10, LoanDurationDays = 14, MaxRenewals = 3, RenewalAllowed = true };
        var member = new Member { FullName = "Borrower", IdType = "University", IdNumber = "RENEW-1", Email = "one@test.edu", Phone = "123", MemberCategory = category };
        var other = new Member { FullName = "Other", IdType = "University", IdNumber = "RENEW-2", Email = "two@test.edu", Phone = "123", MemberCategory = category };
        int type = await db.ResourceTypes.Select(x => x.ResourceTypeId).FirstAsync();
        int subject = await db.SubjectCategories.Select(x => x.SubjectCategoryId).FirstAsync();
        var resource = new Resource { Title = "Renewal Resource", ResourceTypeId = type, SubjectCategoryId = subject, PublicationYear = 2020 };
        var resource2 = new Resource { Title = "Other Resource", ResourceTypeId = type, SubjectCategoryId = subject, PublicationYear = 2020 };
        var loan = new Loan { Member = member, CheckedOutByStaff = assistant, CheckoutAt = DecisionTime.AddDays(-10) };
        var item = new LoanItem { Loan = loan, Copy = new Copy { Resource = resource, Status = "Borrowed" }, DueDate = Due };
        var sibling = new LoanItem { Loan = loan, Copy = new Copy { Resource = resource2, Status = "Borrowed" }, DueDate = Due.AddDays(1) };
        db.AddRange(assistant, manager, other, item, sibling);
        await db.SaveChangesAsync();
        (_assistant, _manager, _loan, _item, _sibling, _borrower, _other, _category, _resource, _otherResource) =
            (assistant.StaffId, manager.StaffId, loan.LoanId, item.LoanItemId, sibling.LoanItemId, member.MemberId, other.MemberId, category.MemberCategoryId, resource.ResourceId, resource2.ResourceId);
        using var client = _host.CreateClient();
        _assistantToken = await LoginAsync(client, "renew.asst");
        _managerToken = await LoginAsync(client, "renew.mgr");
        // JWTs are issued at real current UTC; only the circulation decision clock is then frozen.
        _clock.UtcNow = DecisionTime;
    }

    public async Task DisposeAsync()
    {
        if (_host is not null) await _host.DisposeAsync();
        if (_root is not null) await _root.DisposeAsync();
        await _database.DisposeAsync();
    }

    private static async Task<string> LoginAsync(HttpClient client, string username)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto { Username = username, Password = "Renewal#Test123" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<LoginResponseDto>())!.AccessToken;
    }

    private HttpClient Client(bool manager = false)
    {
        var client = _host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", manager ? _managerToken : _assistantToken);
        return client;
    }

    private async Task<RenewalResultDto> RenewAsync(HttpClient client, object? body = null)
    {
        using var response = await client.PostAsJsonAsync(Route, body ?? new { loanItemId = _item });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<RenewalResultDto>())!;
    }

    [Fact]
    public async Task ApprovalUsesExistingDateAndStaffAndPreservesSiblingAndCopy()
    {
        using var client = Client();
        var result = await RenewAsync(client, new { loanItemId = _item, processedBy = _manager });
        Assert.Equal("Approved", result.Renewal.Decision);
        Assert.Equal(Due, result.Renewal.OldDueDate);
        Assert.Equal(Due.AddDays(14), result.Renewal.NewDueDate);
        Assert.Equal(1, result.RenewalCount);
        Assert.Equal(_assistant, result.Renewal.ProcessedBy);
        Assert.Equal(DecisionTime, result.Renewal.RequestedAt);
        await using var db = _database.CreateDbContext();
        var item = await db.LoanItems.Include(x => x.Copy).SingleAsync(x => x.LoanItemId == _item);
        Assert.Equal(Due.AddDays(14), item.DueDate);
        Assert.Equal(1, item.RenewalCount);
        Assert.Equal("Borrowed", item.Copy.Status);
        Assert.Equal("Active", item.Status);
        var sibling = await db.LoanItems.FindAsync(_sibling);
        Assert.Equal(Due.AddDays(1), sibling!.DueDate);
        Assert.Equal(0, sibling.RenewalCount);
        var persisted = await db.RenewalRequests.SingleAsync();
        Assert.Equal(result.Renewal.RenewalId, persisted.RenewalId);
        Assert.Null(persisted.RejectionReason);
        Assert.Equal(_assistant, persisted.ProcessedBy);
    }

    [Theory]
    [InlineData("Suspended", "Member is Suspended.")]
    [InlineData("Inactive", "Member is Inactive.")]
    [InlineData("Overdue", "Loan item is overdue.")]
    [InlineData("past", "Loan item is overdue.")]
    [InlineData("Closed", "Loan item is no longer Active.")]
    [InlineData("other overdue", "Member has another overdue loan.")]
    [InlineData("disabled", "Member category does not permit renewal.")]
    [InlineData("zero", "Maximum renewal count has been reached.")]
    [InlineData("limit", "Maximum renewal count has been reached.")]
    [InlineData("above limit", "Maximum renewal count has been reached.")]
    public async Task IneligibleApprovalIsDurablyRejectedWithoutItemChange(string scenario, string reason)
    {
        DateOnly oldDate;
        int oldCount;
        string oldStatus;
        await using (var db = _database.CreateDbContext())
        {
            var item = (await db.LoanItems.FindAsync(_item))!;
            var category = (await db.MemberCategories.FindAsync(_category))!;
            var member = (await db.Members.FindAsync(_borrower))!;
            switch (scenario)
            {
                case "Suspended": case "Inactive": member.Status = scenario; break;
                case "Overdue": item.Status = "Overdue"; break;
                case "past": item.DueDate = Due.AddDays(-1); break;
                case "Closed": Close(item); (await db.Copies.FindAsync(item.CopyId))!.Status = "Available"; break;
                case "other overdue": (await db.LoanItems.FindAsync(_sibling))!.DueDate = Due.AddDays(-1); break;
                case "disabled": category.RenewalAllowed = false; break;
                case "zero": category.MaxRenewals = 0; break;
                case "limit": item.RenewalCount = 3; break;
                case "above limit": item.RenewalCount = 4; break;
            }
            await db.SaveChangesAsync();
            (oldDate, oldCount, oldStatus) = (item.DueDate, item.RenewalCount, item.Status);
        }
        using var client = Client();
        var result = await RenewAsync(client);
        Assert.Equal("Rejected", result.Renewal.Decision);
        Assert.Equal(reason, result.Renewal.RejectionReason);
        await using var check = _database.CreateDbContext();
        var after = (await check.LoanItems.FindAsync(_item))!;
        Assert.Equal((oldDate, oldCount, oldStatus), (after.DueDate, after.RenewalCount, after.Status));
        var history = await check.RenewalRequests.SingleAsync();
        Assert.Equal("Rejected", history.Decision);
        Assert.Equal(reason, history.RejectionReason);
        Assert.Equal(oldDate, history.OldDueDate);
        Assert.Null(history.NewDueDate);
        Assert.Equal(_assistant, history.ProcessedBy);
    }

    [Theory]
    [InlineData("Damaged")]
    [InlineData("Lost")]
    [InlineData("Archived")]
    [InlineData("Available")]
    [InlineData("Reserved")]
    public async Task IncompatibleCopyStatusIsDurablyRejectedWithoutItemOrCopyChange(string copyStatus)
    {
        await using (var db = _database.CreateDbContext())
        {
            var item = (await db.LoanItems.Include(x => x.Copy).SingleAsync(x => x.LoanItemId == _item));
            item.Copy.Status = copyStatus;
            await db.SaveChangesAsync();
        }
        using var client = Client();
        var result = await RenewAsync(client);
        Assert.Equal("Rejected", result.Renewal.Decision);
        Assert.Equal($"Physical copy is {copyStatus}.", result.Renewal.RejectionReason);
        Assert.Equal(Due, result.DueDate);
        Assert.Equal(0, result.RenewalCount);
        Assert.Equal("Active", result.Status);
        await using var check = _database.CreateDbContext();
        var after = await check.LoanItems.Include(x => x.Copy).SingleAsync(x => x.LoanItemId == _item);
        Assert.Equal(Due, after.DueDate);
        Assert.Equal(0, after.RenewalCount);
        Assert.Equal("Active", after.Status);
        Assert.Equal(copyStatus, after.Copy.Status);
        var history = await check.RenewalRequests.SingleAsync();
        Assert.Equal("Rejected", history.Decision);
        Assert.Equal($"Physical copy is {copyStatus}.", history.RejectionReason);
        Assert.Equal(Due, history.OldDueDate);
        Assert.Null(history.NewDueDate);
        Assert.Equal(_assistant, history.ProcessedBy);
    }

    private static void Close(LoanItem item)
    {
        item.Status = "Closed";
        item.ReturnedAt = DecisionTime;
        item.ReturnCondition = "Good";
        item.OverdueDays = 1;
    }

    [Theory]
    [InlineData("Waiting", false, false, true)]
    [InlineData("Waiting", true, false, false)]
    [InlineData("Waiting", false, true, false)]
    [InlineData("Cancelled", false, false, false)]
    [InlineData("Expired", false, false, false)]
    [InlineData("Collected", false, false, false)]
    [InlineData("Allocated", false, false, false)]
    public async Task ReservationRuleOnlyBlocksOtherWaitingMembersForSameResource(string status, bool own, bool different, bool rejected)
    {
        await using (var db = _database.CreateDbContext())
        {
            var r = new Reservation { ResourceId = different ? _otherResource : _resource, MemberId = own ? _borrower : _other,
                CreatedBy = _assistant, CreatedAt = DecisionTime.AddDays(-1), Status = status };
            if (status is "Cancelled" or "Expired" or "Collected") r.ClosedAt = DecisionTime;
            if (status == "Cancelled") r.CancelReason = "Cancelled by staff";
            if (status == "Allocated")
            {
                r.AllocatedCopy = new Copy { ResourceId = r.ResourceId, Status = "Reserved" };
                r.AllocatedAt = DecisionTime.AddHours(-1); r.CollectionDeadline = DecisionTime.AddHours(23);
            }
            if (status == "Collected")
            {
                r.LoanItem = new LoanItem { Loan = new Loan { MemberId = r.MemberId, CheckedOutBy = _assistant, CheckoutAt = DecisionTime },
                    Copy = new Copy { ResourceId = r.ResourceId, Status = "Borrowed" }, DueDate = Due.AddDays(14) };
            }
            db.Reservations.Add(r);
            await db.SaveChangesAsync();
        }
        using var client = Client();
        var result = await RenewAsync(client);
        Assert.Equal(rejected ? "Rejected" : "Approved", result.Renewal.Decision);
        Assert.Equal(rejected ? "Resource has pending reservations" : null, result.Renewal.RejectionReason);
        Assert.Equal(rejected ? Due : Due.AddDays(14), result.DueDate);
        await using var check = _database.CreateDbContext();
        Assert.Equal(status, (await check.Reservations.SingleAsync()).Status);
        Assert.Equal(result.Renewal.Decision, (await check.RenewalRequests.SingleAsync()).Decision);
    }

    [Fact]
    public async Task ClosedHistoricalItemDoesNotBlockAndHistoryContainsBothDecisions()
    {
        await using (var db = _database.CreateDbContext())
        {
            var sibling = (await db.LoanItems.FindAsync(_sibling))!;
            Close(sibling); sibling.DueDate = Due.AddDays(-2);
            (await db.Copies.FindAsync(sibling.CopyId))!.Status = "Available";
            await db.SaveChangesAsync();
        }
        using var client = Client(manager: true);
        var first = await RenewAsync(client);
        var second = await RenewAsync(client);
        var third = await RenewAsync(client, new { loanItemId = _item, decision = "Rejected", rejectionReason = "Staff declined" });
        Assert.Equal(_manager, first.Renewal.ProcessedBy);
        Assert.Equal(Due.AddDays(28), second.DueDate);
        Assert.Equal("Rejected", third.Renewal.Decision);
        Assert.Equal("Staff declined", third.Renewal.RejectionReason);
        Assert.Equal(second.DueDate, third.DueDate);
        Assert.Equal(2, third.RenewalCount);
        var history = (await client.GetFromJsonAsync<PagedResult<RenewalHistoryDto>>(Route + "?page=1&pageSize=2"))!;
        Assert.Equal(3, history.TotalCount);
        Assert.Equal(new[] { third.Renewal.RenewalId, second.Renewal.RenewalId }, history.Items.Select(x => x.RenewalId));
        var next = (await client.GetFromJsonAsync<PagedResult<RenewalHistoryDto>>(Route + "?page=2&pageSize=2"))!;
        Assert.Equal(first.Renewal.RenewalId, Assert.Single(next.Items).RenewalId);
    }

    [Fact]
    public async Task OverdueItemInDifferentLoanAlsoBlocksRenewal()
    {
        await using (var db = _database.CreateDbContext())
        {
            db.LoanItems.Add(new LoanItem
            {
                Loan = new Loan { MemberId = _borrower, CheckedOutBy = _assistant, CheckoutAt = DecisionTime.AddDays(-30) },
                Copy = new Copy { ResourceId = _otherResource, Status = "Borrowed" },
                DueDate = Due.AddDays(-2), Status = "Active"
            });
            await db.SaveChangesAsync();
        }
        using var client = Client();
        var result = await RenewAsync(client);
        Assert.Equal("Rejected", result.Renewal.Decision);
        Assert.Equal("Member has another overdue loan.", result.Renewal.RejectionReason);
        await using var check = _database.CreateDbContext();
        Assert.Equal("Rejected", (await check.RenewalRequests.SingleAsync()).Decision);
        Assert.Equal(Due, (await check.LoanItems.FindAsync(_item))!.DueDate);
    }

    [Fact]
    public async Task InvalidRequestsAndAuthenticationNeverCreateHistory()
    {
        using var anonymous = _host.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsJsonAsync(Route, new { loanItemId = _item })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(Route)).StatusCode);
        anonymous.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "invalid-token");
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(Route)).StatusCode);
        using var client = Client();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(Route, new { loanItemId = 0 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(Route, new { loanItemId = _item, decision = "Pending" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(Route, new { loanItemId = _item, decision = "Rejected", rejectionReason = "  " })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/v1/loans/0/renewals", new { loanItemId = _item })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync(Route, new { loanItemId = int.MaxValue })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync("/api/v1/loans/2147483647/renewals", new { loanItemId = _item })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/v1/loans/2147483647/renewals")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(Route + "?page=0")).StatusCode);
        await using var db = _database.CreateDbContext();
        var otherLoan = new Loan { MemberId = _other, CheckedOutBy = _assistant, CheckoutAt = DecisionTime };
        db.Loans.Add(otherLoan); await db.SaveChangesAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync($"/api/v1/loans/{otherLoan.LoanId}/renewals", new { loanItemId = _item })).StatusCode);
        Assert.Empty(await db.RenewalRequests.ToListAsync());
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(3, 2)]
    public async Task ConcurrentRequestsSerializeAndNeverLoseUpdates(int limit, int approvals)
    {
        await using (var db = _database.CreateDbContext())
        {
            (await db.MemberCategories.FindAsync(_category))!.MaxRenewals = limit;
            await db.SaveChangesAsync();
        }
        using var first = Client(); using var second = Client();
        var results = await Task.WhenAll(RenewAsync(first), RenewAsync(second));
        Assert.Equal(approvals, results.Count(r => r.Renewal.Decision == "Approved"));
        await using var check = _database.CreateDbContext();
        var item = (await check.LoanItems.FindAsync(_item))!;
        Assert.Equal(approvals, item.RenewalCount);
        Assert.Equal(Due.AddDays(14 * approvals), item.DueDate);
        var history = await check.RenewalRequests.OrderBy(x => x.RenewalId).ToListAsync();
        Assert.Equal(2, history.Count);
        Assert.Equal(Due, history[0].OldDueDate);
        Assert.Equal(Due.AddDays(14), history[0].NewDueDate);
        Assert.Equal(Due.AddDays(14), history[1].OldDueDate);
        Assert.Equal(approvals == 2 ? Due.AddDays(28) : (DateOnly?)null, history[1].NewDueDate);
    }

    [Fact]
    public async Task FailedHistoryInsertRollsBackApproval()
    {
        await using (var db = _database.CreateDbContext())
        {
            await db.Database.ExecuteSqlRawAsync("""
                CREATE FUNCTION fail_renewal() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN RAISE EXCEPTION 'Test rollback'; RETURN NEW; END; $$;
                CREATE TRIGGER fail_renewal BEFORE INSERT ON public."RenewalRequests"
                FOR EACH ROW EXECUTE FUNCTION fail_renewal();
                """);
        }
        using var client = Client();
        Assert.Equal(HttpStatusCode.InternalServerError, (await client.PostAsJsonAsync(Route, new { loanItemId = _item })).StatusCode);
        await using var check = _database.CreateDbContext();
        var item = (await check.LoanItems.FindAsync(_item))!;
        Assert.Equal(Due, item.DueDate);
        Assert.Equal(0, item.RenewalCount);
        Assert.Empty(await check.RenewalRequests.ToListAsync());
    }
}
