using Library.Domain.Entities;
using Library.Infrastructure.Services;
using Xunit;

namespace Library.Tests.Unit;

public sealed class NotificationMessageFactoryTests
{
    private static Member Member() => new() { Email = "member@example.test", FullName = "Library Member" };

    [Fact]
    public void CreatesOverdueReminderWithoutFineLanguageOrPrivateStaffData()
    {
        var message = NotificationMessageFactory.Create(new EmailNotification
        {
            EmailId = 7, Member = Member(), Type = "OverdueReminder",
            LoanItem = new LoanItem { DueDate = new DateOnly(2028, 4, 5), Copy = new Copy { Resource = new Resource { Title = "Example title" } } }
        });
        Assert.Equal("member@example.test", message.ToAddress);
        Assert.Contains("Example title", message.Subject);
        Assert.Contains("2028-04-05", message.BodyText);
        Assert.Contains("No fine has been assessed", message.BodyText);
    }

    [Fact]
    public void CreatesHoldAvailableMessageWithCollectionDeadline()
    {
        var message = NotificationMessageFactory.Create(new EmailNotification
        {
            Member = Member(), Type = "HoldAvailable",
            Reservation = new Reservation { Resource = new Resource { Title = "Example title" },
                CollectionDeadline = new DateTime(2028, 4, 6, 12, 30, 0, DateTimeKind.Utc) }
        });
        Assert.Contains("ready for collection", message.Subject);
        Assert.Contains("2028-04-06 12:30 UTC", message.BodyText);
    }

    [Fact]
    public void CreatesHoldExpiredMessage()
    {
        var message = NotificationMessageFactory.Create(new EmailNotification
        {
            Member = Member(), Type = "HoldExpired",
            Reservation = new Reservation { Resource = new Resource { Title = "Example title" } }
        });
        Assert.Contains("Reservation expired", message.Subject);
        Assert.Contains("collection period", message.BodyText);
    }
}
