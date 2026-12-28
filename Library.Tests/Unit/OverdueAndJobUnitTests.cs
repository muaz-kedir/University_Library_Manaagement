using Library.Application.DTOs.Overdue;
using Library.Application.Interfaces;
using Library.Application.Validators;
using Library.Infrastructure.BackgroundJobs;
using Library.Infrastructure.Services;
using MailKit.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Library.Tests.Unit;

public sealed class OverdueAndJobUnitTests
{
    [Theory]
    [InlineData(null, "overdueDays", "desc", 1, 10, true)]
    [InlineData(1, "dueDate", "asc", 2, 50, true)]
    [InlineData(0, "overdueDays", "desc", 1, 10, false)]
    [InlineData(1, "invalid", "desc", 1, 10, false)]
    [InlineData(1, "overdueDays", "sideways", 1, 10, false)]
    [InlineData(1, "overdueDays", "desc", 0, 10, false)]
    [InlineData(1, "overdueDays", "desc", 1, 101, false)]
    public void ValidatesOverdueQuery(int? categoryId, string sortBy, string sortDir, int page, int pageSize, bool valid)
    {
        var result = new OverdueQueryValidator().Validate(new OverdueQueryDto
        {
            MemberCategoryId = categoryId,
            SortBy = sortBy,
            SortDirection = sortDir,
            Page = page,
            PageSize = pageSize
        });
        Assert.Equal(valid, result.IsValid);
    }

    [Fact]
    public void SmtpOptionsValidatorRejectsInsecureAndIncompleteConfigurations()
    {
        var validator = new SmtpOptionsValidator();

        Assert.True(validator.Validate(null, new SmtpOptions { Enabled = false }).Succeeded);
        Assert.True(validator.Validate(null, new SmtpOptions { Enabled = true, Host = "smtp.test", Port = 587, SecurityMode = "StartTls", FromAddress = "lib@test.edu", Username = "u", Password = "p" }).Succeeded);
        Assert.False(validator.Validate(null, new SmtpOptions { Enabled = true, Host = "", Port = 587, SecurityMode = "StartTls", FromAddress = "lib@test.edu" }).Succeeded);
        Assert.False(validator.Validate(null, new SmtpOptions { Enabled = true, Host = "smtp.test", Port = 587, SecurityMode = "None", FromAddress = "lib@test.edu" }).Succeeded);
        Assert.False(validator.Validate(null, new SmtpOptions { Enabled = true, Host = "smtp.test", Port = 587, SecurityMode = "StartTls", FromAddress = "not-an-email" }).Succeeded);
        Assert.False(validator.Validate(null, new SmtpOptions { Enabled = true, Host = "smtp.test", Port = 587, SecurityMode = "StartTls", FromAddress = "lib@test.edu", Username = "u", Password = "" }).Succeeded);
        Assert.False(validator.Validate(null, new SmtpOptions { Enabled = false, TimeoutMs = 100 }).Succeeded);
        Assert.Equal(SecureSocketOptions.SslOnConnect, SmtpEmailSender.ResolveSecurityMode("SslOnConnect", 465));
        Assert.Equal(SecureSocketOptions.StartTls, SmtpEmailSender.ResolveSecurityMode("StartTls", 587));
        Assert.Throws<InvalidOperationException>(() => SmtpEmailSender.ResolveSecurityMode("None", 25));
    }

    private sealed class FailingNotificationService : INotificationService
    {
        public int Calls { get; private set; }
        public Task<int> ProcessPendingAsync(CancellationToken cancellationToken = default)
        {
            Calls++;
            throw new InvalidOperationException("Simulated transient outage");
        }
    }

    [Fact]
    public async Task NotificationDispatchJobUsesBoundedRetriesOnBatchFailure()
    {
        var failing = new FailingNotificationService();
        var services = new ServiceCollection()
            .AddSingleton<INotificationService>(failing)
            .BuildServiceProvider();
        var job = new NotificationDispatchJob(
            services.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new BackgroundJobsOptions { Enabled = true, MaxConsecutiveFailures = 3, RetryBackoffMinutes = 1 }),
            NullLogger<NotificationDispatchJob>.Instance);

        await job.RunPassAsync(maxFailures: 3, baseBackoff: TimeSpan.FromMilliseconds(1), CancellationToken.None);
        Assert.Equal(3, failing.Calls);
    }

    [Fact]
    public async Task DisabledJobsExitImmediatelyWithoutRunning()
    {
        var failing = new FailingNotificationService();
        var services = new ServiceCollection()
            .AddSingleton<INotificationService>(failing)
            .BuildServiceProvider();
        var job = new NotificationDispatchJob(
            services.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new BackgroundJobsOptions { Enabled = false, RunOnStartup = true }),
            NullLogger<NotificationDispatchJob>.Instance);

        await job.StartAsync(CancellationToken.None);
        await job.StopAsync(CancellationToken.None);
        Assert.Equal(0, failing.Calls);
    }
}
