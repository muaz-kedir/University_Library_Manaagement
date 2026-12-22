using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Library.Application.Common;
using Library.Application.DTOs.Auth;
using Library.Application.DTOs.Renewals;
using Library.Application.DTOs.Returns;
using Library.Application.DTOs.Loans;
using Library.Application.Interfaces;
using Library.Domain.Entities;
using Library.Infrastructure.Data;
using Library.Infrastructure.Data.Seed;
using Library.Tests.Fixtures;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Data.Common;
using Xunit;

namespace Library.Tests.Integration;

public sealed class ReturnProcessingIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlTestFixture _database = new();
    private readonly TestClock _clock = new();
    private ApiFoundationFactory _root = null!;
    private WebApplicationFactory<Program> _host = null!;
    private string _assistantToken = null!, _managerToken = null!;
    private int _assistant, _manager, _loan, _item, _sibling, _borrower, _other, _category, _resource, _otherResource;
    private static readonly DateTime DecisionTime = new(2028, 12, 17, 22, 30, 0, DateTimeKind.Utc);
    private static readonly DateOnly Due = new(2028, 12, 18);
    private const string Route = "/api/v1/returns";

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
        var password = BCrypt.Net.BCrypt.HashPassword("Return#Test123");
        var assistant = new StaffUser { FullName = "Assistant", Username = "return.asst", Email = "asst@test.edu", PasswordHash = password, RoleId = roles["Assistant"] };
        var manager = new StaffUser { FullName = "Manager", Username = "return.mgr", Email = "mgr@test.edu", PasswordHash = password, RoleId = roles["Manager"] };
        var category = new MemberCategory { CategoryName = "Return Test", IdType = "University", MaxLoans = 10, LoanDurationDays = 14, MaxRenewals = 3, RenewalAllowed = true };
        var member = new Member { FullName = "Borrower", IdType = "University", IdNumber = "RETURN-1", Email = "one@test.edu", Phone = "123", MemberCategory = category };
        var other = new Member { FullName = "Other", IdType = "University", IdNumber = "RETURN-2", Email = "two@test.edu", Phone = "123", MemberCategory = category };
        int type = await db.ResourceTypes.Select(x => x.ResourceTypeId).FirstAsync();
        int subject = await db.SubjectCategories.Select(x => x.SubjectCategoryId).FirstAsync();
        var resource = new Resource { Title = "Return Resource", ResourceTypeId = type, SubjectCategoryId = subject, PublicationYear = 2020 };
        var resource2 = new Resource { Title = "Return Resource Second", ResourceTypeId = type, SubjectCategoryId = subject, PublicationYear = 2020 };
        var loan = new Loan { Member = member, CheckedOutByStaff = assistant, CheckoutAt = DecisionTime.AddDays(-10) };
        var item = new LoanItem { Loan = loan, Copy = new Copy { Resource = resource, Status = "Borrowed", Barcode = "RET-001" }, DueDate = Due };
        var sibling = new LoanItem { Loan = loan, Copy = new Copy { Resource = resource2, Status = "Borrowed", Barcode = "RET-002" }, DueDate = Due.AddDays(1) };
        db.AddRange(assistant, manager, other, item, sibling);
        await db.SaveChangesAsync();
        (_assistant, _manager, _loan, _item, _sibling, _borrower, _other, _category, _resource, _otherResource) =
            (assistant.StaffId, manager.StaffId, loan.LoanId, item.LoanItemId, sibling.LoanItemId, member.MemberId, other.MemberId, category.MemberCategoryId, resource.ResourceId, resource2.ResourceId);
        using var client = _host.CreateClient();
        _assistantToken = await LoginAsync(client, "return.asst");
        _managerToken = await LoginAsync(client, "return.mgr");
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
        using var response = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto { Username = username, Password = "Return#Test123" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<LoginResponseDto>())!.AccessToken;
    }

    private HttpClient Client(bool manager = false)
    {
        var client = _host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", manager ? _managerToken : _assistantToken);
        return client;
    }

    private async Task<ReturnResultDto> ReturnAsync(HttpClient client, int? id = null, string condition = "Good", string? note = null)
    {
        using var response = await client.PostAsJsonAsync(Route, new { loanItemId = id ?? _item, returnCondition = condition, returnNote = note, returnedBy = _manager });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ReturnResultDto>())!;
    }

    private async Task<int> AddWaitingAsync(int memberId, DateTime created, int? resourceId = null)
    {
        await using var db = _database.CreateDbContext();
        var row = new Reservation { ResourceId = resourceId ?? _resource, MemberId = memberId,
            CreatedBy = _assistant, CreatedAt = created, Status = "Waiting" };
        db.Reservations.Add(row); await db.SaveChangesAsync(); return row.ReservationId;
    }

    private async Task<int> AddMemberAsync(string key, string status = "Active")
    {
        await using var db = _database.CreateDbContext();
        var member = new Member { FullName = key, IdType = "University", IdNumber = key,
            Email = $"{key}@test.edu", Phone = "123", MemberCategoryId = _category, Status = status };
        db.Members.Add(member); await db.SaveChangesAsync(); return member.MemberId;
    }

    [Fact]
    public async Task GoodReturnClosesOnlyTargetAndPermitsCheckout()
    {
        using var client = Client();
        var result = await ReturnAsync(client, note: "  Checked  ");
        Assert.Equal("Good", result.ReturnCondition); Assert.Equal("Checked", result.ReturnNote);
        Assert.Equal("Closed", result.Status); Assert.Equal("Available", result.CopyStatus);
        Assert.Equal(DecisionTime, result.ReturnedAt); Assert.Equal(_assistant, result.ReturnedBy);
        Assert.Equal(0, result.OverdueDays); Assert.Null(result.Allocation);
        await using (var db = _database.CreateDbContext())
        {
            var item = await db.LoanItems.Include(x => x.Copy).SingleAsync(x => x.LoanItemId == _item);
            Assert.Equal("Closed", item.Status); Assert.Equal("Available", item.Copy.Status);
            Assert.Equal(DecisionTime, item.ReturnedAt); Assert.Equal(_assistant, item.ReturnedBy);
            Assert.Equal("Good", item.ReturnCondition); Assert.Equal("Checked", item.ReturnNote);
            var sibling = (await db.LoanItems.FindAsync(_sibling))!;
            Assert.Equal("Active", sibling.Status); Assert.Null(sibling.ReturnedAt);
            Assert.Empty(await db.MemberStatusHistory.ToListAsync());
        }
        using var checkout = await client.PostAsJsonAsync("/api/v1/loans", new { memberId = _other, copyIds = new[] { result.CopyId } });
        Assert.Equal(HttpStatusCode.Created, checkout.StatusCode);
    }

    [Theory]
    [InlineData("Damaged", "Damaged")]
    [InlineData("Lost/Missing", "Lost")]
    public async Task NonGoodReturnDoesNotAllocateOrResolve(string condition, string copyStatus)
    {
        await AddWaitingAsync(_other, DecisionTime.AddDays(-1));
        using var client = Client(manager: true);
        var result = await ReturnAsync(client, condition: condition, note: "Condition report");
        Assert.Equal(_manager, result.ReturnedBy); Assert.Equal(condition, result.ReturnCondition);
        Assert.Equal(copyStatus, result.CopyStatus); Assert.Equal("Closed", result.Status); Assert.Null(result.Allocation);
        await using var db = _database.CreateDbContext();
        Assert.Equal("Waiting", (await db.Reservations.SingleAsync()).Status);
        Assert.Empty(await db.EmailNotifications.ToListAsync()); Assert.Empty(await db.CopyResolutions.ToListAsync());
        var item = await db.LoanItems.Include(x => x.Copy).SingleAsync(x => x.LoanItemId == _item);
        Assert.Equal("Condition report", item.ReturnNote); Assert.Equal(copyStatus, item.Copy.Status);
        Assert.Equal(condition, item.ReturnCondition); Assert.Equal("Closed", item.Status);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/v1/loans", new { memberId = _other, copyIds = new[] { result.CopyId } })).StatusCode);
    }

    [Theory]
    [InlineData("2028-12-19", "Active", 0)]
    [InlineData("2028-12-18", "Active", 0)]
    [InlineData("2028-12-17", "Active", 1)]
    [InlineData("2028-12-15", "Overdue", 3)]
    [InlineData("2028-11-30", "Active", 18)]
    [InlineData("2027-12-31", "Overdue", 353)]
    [InlineData("2028-02-29", "Active", 293)]
    public async Task OverdueHistoryUsesLocalCalendar(string date, string status, int days)
    {
        var due = DateOnly.ParseExact(date, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        await using (var db = _database.CreateDbContext())
        {
            var item = (await db.LoanItems.FindAsync(_item))!; item.DueDate = due; item.Status = status;
            await db.SaveChangesAsync();
        }
        using var client = Client(); var result = await ReturnAsync(client);
        Assert.Equal(days, result.OverdueDays); Assert.Equal(due, result.DueDate);
        await using var check = _database.CreateDbContext();
        Assert.Equal(days, (await check.LoanItems.FindAsync(_item))!.OverdueDays);
    }

    [Theory]
    [InlineData("Suspended")]
    [InlineData("Inactive")]
    public async Task MemberStatusDoesNotPreventReturn(string status)
    {
        await using (var db = _database.CreateDbContext())
        {
            (await db.Members.FindAsync(_borrower))!.Status = status;
            (await db.LoanItems.FindAsync(_sibling))!.DueDate = Due.AddDays(-3);
            (await db.MemberCategories.FindAsync(_category))!.RenewalAllowed = false;
            await db.SaveChangesAsync();
        }
        using var client = Client(); Assert.Equal("Closed", (await ReturnAsync(client)).Status);
        await using var check = _database.CreateDbContext();
        Assert.Equal(status, (await check.Members.FindAsync(_borrower))!.Status);
        Assert.Empty(await check.MemberStatusHistory.ToListAsync());
    }

    [Fact]
    public async Task LookupSupportsFiltersPagingAndExcludesClosed()
    {
        using var client = Client();
        await using (var db = _database.CreateDbContext())
        {
            var sibling = (await db.LoanItems.FindAsync(_sibling))!; sibling.Status = "Overdue"; sibling.DueDate = Due.AddDays(-2);
            await db.SaveChangesAsync();
        }
        async Task<PagedResult<OpenReturnItemDto>> Get(string query) => (await client.GetFromJsonAsync<PagedResult<OpenReturnItemDto>>(Route + "/open-items?" + query))!;
        Assert.Equal(2, (await Get($"memberId={_borrower}")).TotalCount);
        Assert.Equal(2, (await Get("idType=University&idNumber=RETURN-1")).TotalCount);
        var first = Assert.Single((await Get("barcode=ret-001")).Items);
        Assert.Equal(_item, first.LoanItemId); Assert.Equal(_loan, first.LoanId);
        Assert.Equal(_item, Assert.Single((await Get($"copyId={first.CopyId}")).Items).LoanItemId);
        Assert.Equal(_item, Assert.Single((await Get($"loanItemId={_item}")).Items).LoanItemId);
        var page = await Get("resourceTitle=return%20resource&pageSize=1&page=1");
        var next = await Get("resourceTitle=return%20resource&pageSize=1&page=2");
        Assert.Equal(2, page.TotalCount); Assert.NotEqual(Assert.Single(page.Items).LoanItemId, Assert.Single(next.Items).LoanItemId);
        Assert.Equal(2, Assert.Single((await Get("barcode=ret-002")).Items).OverdueDays);
        Assert.Empty((await Get("barcode=not-found")).Items);
        await ReturnAsync(client);
        Assert.Empty((await Get($"loanItemId={_item}")).Items);
        Assert.Equal(1, (await Get($"memberId={_borrower}")).TotalCount);
    }

    [Fact]
    public async Task RenewedDueDateAndHistoryArePreserved()
    {
        using var client = Client();
        var response = await client.PostAsJsonAsync($"/api/v1/loans/{_loan}/renewals", new { loanItemId = _item });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var renewal = (await response.Content.ReadFromJsonAsync<RenewalResultDto>())!;
        Assert.Equal("Approved", renewal.Renewal.Decision);
        _clock.UtcNow = DecisionTime.AddDays(16);
        var result = await ReturnAsync(client); Assert.Equal(Due.AddDays(14), result.DueDate); Assert.Equal(2, result.OverdueDays);
        await using var db = _database.CreateDbContext();
        Assert.Equal(renewal.Renewal.RenewalId, (await db.RenewalRequests.SingleAsync()).RenewalId);
        Assert.Equal(1, (await db.LoanItems.FindAsync(_item))!.RenewalCount);
    }

    [Fact]
    public async Task GoodReturnAllocatesFirstActiveWaitingMemberAndPersistsNotification()
    {
        var suspended = await AddMemberAsync("suspended", "Suspended");
        var inactive = await AddMemberAsync("inactive", "Inactive");
        var second = await AddMemberAsync("second");
        var skipped1 = await AddWaitingAsync(suspended, DecisionTime.AddDays(-4));
        var skipped2 = await AddWaitingAsync(inactive, DecisionTime.AddDays(-3));
        var winner = await AddWaitingAsync(_other, DecisionTime.AddDays(-2));
        var tied = await AddWaitingAsync(second, DecisionTime.AddDays(-2));
        await AddWaitingAsync(_borrower, DecisionTime.AddDays(-5), _otherResource);
        await using (var db = _database.CreateDbContext())
        {
            (await db.LibrarySettings.SingleAsync()).CollectionPeriodHours = 7;
            await db.SaveChangesAsync();
        }
        using var client = Client(); var result = await ReturnAsync(client);
        var allocated = Assert.IsType<ReturnAllocationDto>(result.Allocation);
        Assert.Equal(winner, allocated.ReservationId); Assert.Equal(_other, allocated.MemberId);
        Assert.Equal(result.CopyId, allocated.CopyId); Assert.Equal(DecisionTime, allocated.AllocatedAt);
        Assert.Equal(DecisionTime.AddHours(7), allocated.CollectionDeadline); Assert.Equal("Reserved", result.CopyStatus);
        await using var check = _database.CreateDbContext();
        var reservation = (await check.Reservations.FindAsync(winner))!;
        Assert.Equal("Allocated", reservation.Status); Assert.Equal(result.CopyId, reservation.AllocatedCopyId);
        Assert.Equal(DecisionTime.AddDays(-2), reservation.CreatedAt);
        Assert.Equal(DecisionTime, reservation.AllocatedAt); Assert.Equal(DecisionTime.AddHours(7), reservation.CollectionDeadline);
        foreach (var id in new[] { skipped1, skipped2, tied }) Assert.Equal("Waiting", (await check.Reservations.FindAsync(id))!.Status);
        var email = await check.EmailNotifications.SingleAsync();
        Assert.Equal(winner, email.ReservationId); Assert.Equal(_other, email.MemberId); Assert.Equal("HoldAvailable", email.Type);
        Assert.Equal("Pending", email.Status); Assert.Equal(0, email.AttemptCount); Assert.Null(email.SentAt); Assert.Equal(DecisionTime, email.CreatedAt);
    }

    [Theory]
    [InlineData("Suspended")]
    [InlineData("Inactive")]
    public async Task NoEligibleWaitingMemberMakesCopyAvailable(string status)
    {
        var member = await AddMemberAsync("waiting", status); await AddWaitingAsync(member, DecisionTime);
        using var client = Client(); var result = await ReturnAsync(client);
        Assert.Equal("Available", result.CopyStatus); Assert.Null(result.Allocation);
        await using var db = _database.CreateDbContext(); Assert.Equal("Waiting", (await db.Reservations.SingleAsync()).Status);
        Assert.Empty(await db.EmailNotifications.ToListAsync());
    }

    [Theory]
    [InlineData("Cancelled")]
    [InlineData("Expired")]
    [InlineData("Collected")]
    [InlineData("Allocated")]
    public async Task NonWaitingReservationIsNeverReallocated(string status)
    {
        await using (var db = _database.CreateDbContext())
        {
            var row = new Reservation { ResourceId = _resource, MemberId = _other, CreatedBy = _assistant,
                CreatedAt = DecisionTime.AddDays(-2), Status = status };
            if (status is "Cancelled" or "Expired" or "Collected") row.ClosedAt = DecisionTime.AddDays(-1);
            if (status == "Cancelled") row.CancelReason = "Cancelled";
            if (status == "Allocated")
            {
                row.AllocatedCopy = new Copy { ResourceId = _resource, Status = "Reserved" };
                row.AllocatedAt = DecisionTime.AddHours(-1); row.CollectionDeadline = DecisionTime.AddHours(23);
            }
            if (status == "Collected")
                row.LoanItem = new LoanItem { Loan = new Loan { MemberId = _other, CheckedOutBy = _assistant, CheckoutAt = DecisionTime.AddDays(-1) },
                    Copy = new Copy { ResourceId = _resource, Status = "Borrowed" }, DueDate = Due.AddDays(10) };
            db.Reservations.Add(row); await db.SaveChangesAsync();
        }
        using var client = Client(); var result = await ReturnAsync(client);
        Assert.Equal("Available", result.CopyStatus); Assert.Null(result.Allocation);
        await using var check = _database.CreateDbContext(); Assert.Equal(status, (await check.Reservations.SingleAsync()).Status);
        Assert.Empty(await check.EmailNotifications.ToListAsync());
    }

    [Fact]
    public async Task PriorOverdueNotificationIsPreservedOnClosure()
    {
        await using (var db = _database.CreateDbContext())
        {
            (await db.LoanItems.FindAsync(_item))!.DueDate = Due.AddDays(-2);
            db.EmailNotifications.Add(new EmailNotification { MemberId = _borrower, LoanItemId = _item,
                Type = "OverdueReminder", ReminderDate = Due.AddDays(-1), Status = "Pending", CreatedAt = DecisionTime.AddDays(-1) });
            await db.SaveChangesAsync();
        }
        using var client = Client(); Assert.Equal(2, (await ReturnAsync(client)).OverdueDays);
        await using var check = _database.CreateDbContext();
        var email = await check.EmailNotifications.SingleAsync(); Assert.Equal("OverdueReminder", email.Type); Assert.Equal("Pending", email.Status);
        Assert.Equal("Closed", (await check.LoanItems.FindAsync(_item))!.Status);
    }

    [Fact]
    public async Task PriorOverdueNotificationIsPreservedOnLostMissingClosure()
    {
        await using (var db = _database.CreateDbContext())
        {
            (await db.LoanItems.FindAsync(_item))!.DueDate = Due.AddDays(-2);
            db.EmailNotifications.Add(new EmailNotification { MemberId = _borrower, LoanItemId = _item,
                Type = "OverdueReminder", ReminderDate = Due.AddDays(-1), Status = "Pending", CreatedAt = DecisionTime.AddDays(-1) });
            await db.SaveChangesAsync();
        }
        using var client = Client();
        var result = await ReturnAsync(client, condition: "Lost/Missing", note: "Confirmed lost during shelf audit");
        Assert.Equal(2, result.OverdueDays);
        Assert.Equal("Lost/Missing", result.ReturnCondition);
        Assert.Equal("Lost", result.CopyStatus);
        Assert.Equal("Closed", result.Status);
        await using var check = _database.CreateDbContext();
        var email = await check.EmailNotifications.SingleAsync();
        Assert.Equal("OverdueReminder", email.Type);
        Assert.Equal("Pending", email.Status);
        var item = await check.LoanItems.Include(x => x.Copy).SingleAsync(x => x.LoanItemId == _item);
        Assert.Equal("Closed", item.Status);
        Assert.Equal("Lost", item.Copy.Status);
    }

    [Fact]
    public async Task EmptyIdTypeIsTreatedAsOmittedAndILikeEscapesWildcards()
    {
        using var client = Client();
        var emptyResp = await client.GetAsync(Route + "/open-items?idType=");
        Assert.Equal(HttpStatusCode.OK, emptyResp.StatusCode);
        Assert.Equal(2, (await emptyResp.Content.ReadFromJsonAsync<PagedResult<OpenReturnItemDto>>())!.TotalCount);

        var wsResp = await client.GetAsync(Route + "/open-items?idType=%20%20");
        Assert.Equal(HttpStatusCode.OK, wsResp.StatusCode);
        Assert.Equal(2, (await wsResp.Content.ReadFromJsonAsync<PagedResult<OpenReturnItemDto>>())!.TotalCount);

        // Underscore must match literally under ESCAPE '\', not act as a single-character wildcard matching '-'.
        var escapedResp = await client.GetFromJsonAsync<PagedResult<OpenReturnItemDto>>(Route + "/open-items?barcode=RET_001");
        Assert.Empty(escapedResp!.Items);
    }

    [Fact]
    public async Task InvalidUnauthorizedAndDuplicateRequestsPreserveHistory()
    {
        using var anon = _host.CreateClient();
        var body = new { loanItemId = _item, returnCondition = "Good" };
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.PostAsJsonAsync(Route, body)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync(Route + "/open-items")).StatusCode);
        anon.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "invalid-token");
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.PostAsJsonAsync(Route, body)).StatusCode);
        using var client = Client();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(Route, new { loanItemId = _item })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(Route, new { loanItemId = _item, returnCondition = "Damaged", returnNote = "  " })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(Route + "/open-items?page=0")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync(Route, new { loanItemId = int.MaxValue, returnCondition = "Good" })).StatusCode);
        var first = await ReturnAsync(client);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(Route, new { loanItemId = _item, returnCondition = "Damaged", returnNote = "Different" })).StatusCode);
        await using var db = _database.CreateDbContext(); var item = (await db.LoanItems.FindAsync(_item))!;
        Assert.Equal(first.ReturnedAt, item.ReturnedAt); Assert.Equal("Good", item.ReturnCondition); Assert.Null(item.ReturnNote);
    }

    [Fact]
    public async Task InconsistentCopyStateIsRejected()
    {
        await using (var db = _database.CreateDbContext())
        {
            var item = await db.LoanItems.Include(x => x.Copy).SingleAsync(x => x.LoanItemId == _item);
            item.Copy.Status = "Available"; await db.SaveChangesAsync();
        }
        using var client = Client();
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(Route, new { loanItemId = _item, returnCondition = "Good" })).StatusCode);
        await using var check = _database.CreateDbContext(); Assert.Null((await check.LoanItems.FindAsync(_item))!.ReturnedAt);
    }

    [Theory]
    [InlineData("Good")]
    [InlineData("Damaged")]
    public async Task ConcurrentReturnsOnlyOneCommits(string secondCondition)
    {
        using var first = Client(); using var second = Client();
        var results = await Task.WhenAll(first.PostAsJsonAsync(Route, new { loanItemId = _item, returnCondition = "Good" }),
            second.PostAsJsonAsync(Route, new { loanItemId = _item, returnCondition = secondCondition, returnNote = "Note" }));
        Assert.Single(results, x => x.StatusCode == HttpStatusCode.OK); Assert.Single(results, x => x.StatusCode == HttpStatusCode.Conflict);
        await using var db = _database.CreateDbContext(); var item = await db.LoanItems.Include(x => x.Copy).SingleAsync(x => x.LoanItemId == _item);
        Assert.Equal("Closed", item.Status); Assert.Equal(item.ReturnCondition == "Good" ? "Available" : "Damaged", item.Copy.Status);
    }

    [Fact]
    public async Task ConcurrentRenewalAndReturnHaveConsistentSerializedOutcome()
    {
        using var first = Client(); using var second = Client();
        var results = await Task.WhenAll(first.PostAsJsonAsync(Route, new { loanItemId = _item, returnCondition = "Good" }),
            second.PostAsJsonAsync($"/api/v1/loans/{_loan}/renewals", new { loanItemId = _item }));
        Assert.All(results, x => Assert.Equal(HttpStatusCode.OK, x.StatusCode));
        var returned = (await results[0].Content.ReadFromJsonAsync<ReturnResultDto>())!;
        var renewed = (await results[1].Content.ReadFromJsonAsync<RenewalResultDto>())!;
        await using var db = _database.CreateDbContext(); var item = (await db.LoanItems.FindAsync(_item))!;
        Assert.Equal("Closed", item.Status); Assert.Equal(returned.DueDate, item.DueDate);
        Assert.Equal(renewed.Renewal.Decision == "Approved" ? Due.AddDays(14) : Due, item.DueDate);
        Assert.Equal(renewed.Renewal.Decision == "Approved" ? 1 : 0, item.RenewalCount);
        Assert.Single(await db.RenewalRequests.ToListAsync());
    }

    [Fact]
    public async Task ConcurrentCopiesOfSameResourceDoNotDoubleAllocate()
    {
        await using (var db = _database.CreateDbContext())
        {
            var sibling = await db.LoanItems.Include(x => x.Copy).SingleAsync(x => x.LoanItemId == _sibling);
            sibling.Copy.ResourceId = _resource; await db.SaveChangesAsync();
        }
        await AddWaitingAsync(_other, DecisionTime);
        using var first = Client(); using var second = Client();
        var results = await Task.WhenAll(ReturnAsync(first), ReturnAsync(second, _sibling));
        Assert.Single(results, x => x.CopyStatus == "Reserved"); Assert.Single(results, x => x.CopyStatus == "Available");
        await using var check = _database.CreateDbContext(); Assert.Single(await check.EmailNotifications.ToListAsync());
        Assert.Equal("Allocated", (await check.Reservations.SingleAsync()).Status);
        Assert.All(await check.LoanItems.ToListAsync(), x => Assert.Equal("Closed", x.Status));
    }

    [Theory]
    [InlineData("Copies")]
    [InlineData("EmailNotifications")]
    public async Task PersistenceFailureRollsBackEntireReturn(string table)
    {
        await AddWaitingAsync(_other, DecisionTime);
        await using (var db = _database.CreateDbContext())
        {
            await db.Database.ExecuteSqlRawAsync("""
                CREATE FUNCTION fail_return() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN RAISE EXCEPTION 'Test rollback'; RETURN NEW; END; $$;
                """);
            // Fixed test-controlled alternatives only; no external identifier interpolation.
            await db.Database.ExecuteSqlRawAsync(table == "Copies" ?
                "CREATE TRIGGER fail_return BEFORE UPDATE ON public.\"Copies\" FOR EACH ROW EXECUTE FUNCTION fail_return();" :
                "CREATE TRIGGER fail_return BEFORE INSERT ON public.\"EmailNotifications\" FOR EACH ROW EXECUTE FUNCTION fail_return();");
        }
        using var client = Client();
        Assert.Equal(HttpStatusCode.InternalServerError, (await client.PostAsJsonAsync(Route, new { loanItemId = _item, returnCondition = "Good" })).StatusCode);
        await using var check = _database.CreateDbContext(); var item = await check.LoanItems.Include(x => x.Copy).SingleAsync(x => x.LoanItemId == _item);
        Assert.Equal("Active", item.Status); Assert.Null(item.ReturnedAt); Assert.Equal("Borrowed", item.Copy.Status);
        Assert.Equal("Waiting", (await check.Reservations.SingleAsync()).Status); Assert.Empty(await check.EmailNotifications.ToListAsync());
    }

    private sealed class QueueInjectionInterceptor(int maxInjections, Func<int, Task> injectAsync) : DbCommandInterceptor
    {
        private int _injected;

        private async Task MaybeInjectAsync(DbCommand command)
        {
            if (command.CommandText.Contains("FROM public.\"Resources\"", StringComparison.Ordinal) &&
                command.CommandText.Contains("FOR UPDATE", StringComparison.Ordinal) &&
                Interlocked.Increment(ref _injected) <= maxInjections)
            {
                await injectAsync(_injected);
            }
        }

        public override async ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            await MaybeInjectAsync(command);
            return result;
        }

        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            await MaybeInjectAsync(command);
            return result;
        }
    }

    [Theory]
    [InlineData(1, HttpStatusCode.OK)]
    [InlineData(5, HttpStatusCode.Conflict)]
    public async Task QueueChangeRetryHandlesOneRaceAndConflictsAfterFiveAttempts(int injections, HttpStatusCode expectedStatus)
    {
        var injectedMemberIds = new List<int>();
        var interceptor = new QueueInjectionInterceptor(injections, async n =>
        {
            var newMemberId = await AddMemberAsync($"race-{n}");
            await AddWaitingAsync(newMemberId, DecisionTime.AddMinutes(-10 + n));
            injectedMemberIds.Add(newMemberId);
        });

        await using var customHost = _root.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IClock>();
            services.AddSingleton<IClock>(_clock);
            services.RemoveAll<DbContextOptions<LibraryDbContext>>();
            services.RemoveAll<LibraryDbContext>();
            services.AddDbContext<LibraryDbContext>(options =>
                options.UseNpgsql(_database.ConnectionString, npgsql =>
                        npgsql.MigrationsAssembly(typeof(LibraryDbContext).Assembly.FullName))
                    .AddInterceptors(interceptor));
        }));

        using var client = customHost.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _assistantToken);
        using var response = await client.PostAsJsonAsync(Route, new { loanItemId = _item, returnCondition = "Good" });
        Assert.Equal(expectedStatus, response.StatusCode);

        await using var check = _database.CreateDbContext();
        var item = await check.LoanItems.Include(x => x.Copy).SingleAsync(x => x.LoanItemId == _item);
        if (expectedStatus == HttpStatusCode.OK)
        {
            var body = (await response.Content.ReadFromJsonAsync<ReturnResultDto>())!;
            Assert.Equal("Closed", item.Status);
            Assert.Equal("Reserved", item.Copy.Status);
            Assert.NotNull(body.Allocation);
            Assert.Equal(injectedMemberIds[0], body.Allocation!.MemberId);
            Assert.Single(await check.EmailNotifications.ToListAsync());
        }
        else
        {
            Assert.Equal(5, injectedMemberIds.Count);
            Assert.Equal("Active", item.Status);
            Assert.Null(item.ReturnedAt);
            Assert.Equal("Borrowed", item.Copy.Status);
            Assert.Empty(await check.EmailNotifications.ToListAsync());
            Assert.All(await check.Reservations.ToListAsync(), r => Assert.Equal("Waiting", r.Status));
        }
    }

}
