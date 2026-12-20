using Library.Domain.Constants;
using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Data.Configurations;

public class EmailNotificationConfiguration : IEntityTypeConfiguration<EmailNotification>
{
    public void Configure(EntityTypeBuilder<EmailNotification> builder)
    {
        builder.ToTable("EmailNotifications", "public", t =>
        {
            t.HasCheckConstraint(
                "CK_EmailNotifications_Type",
                "\"Type\" IN ('OverdueReminder', 'HoldAvailable', 'HoldExpired')");

            t.HasCheckConstraint(
                "CK_EmailNotifications_Status",
                "\"Status\" IN ('Pending', 'Sent', 'Failed')");

            // Technical Corrections Addendum 2.5
            t.HasCheckConstraint(
                "CK_EmailNotifications_AttemptCount",
                "\"AttemptCount\" BETWEEN 0 AND 3");

            t.HasCheckConstraint(
                "CK_EmailNotifications_Target",
                "(\"Type\" = 'OverdueReminder' AND \"LoanItemId\" IS NOT NULL AND \"ReservationId\" IS NULL) OR " +
                "(\"Type\" IN ('HoldAvailable', 'HoldExpired') AND \"ReservationId\" IS NOT NULL AND \"LoanItemId\" IS NULL)");

            t.HasCheckConstraint(
                "CK_EmailNotifications_ReminderDate",
                "(\"Type\" = 'OverdueReminder' AND \"ReminderDate\" IS NOT NULL) OR " +
                "(\"Type\" IN ('HoldAvailable', 'HoldExpired') AND \"ReminderDate\" IS NULL)");

            t.HasCheckConstraint(
                "CK_EmailNotifications_SentAt",
                "(\"Status\" = 'Sent' AND \"SentAt\" IS NOT NULL) OR (\"Status\" <> 'Sent' AND \"SentAt\" IS NULL)");
        });

        builder.HasKey(en => en.EmailId)
            .HasName("PK_EmailNotifications");

        builder.Property(en => en.EmailId)
            .ValueGeneratedOnAdd();

        builder.Property(en => en.Type)
            .HasColumnType("varchar(30)")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(en => en.ReminderDate)
            .HasColumnType("date");

        builder.Property(en => en.Status)
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .HasDefaultValue(DomainConstants.EmailStatuses.Pending)
            .IsRequired();

        builder.Property(en => en.AttemptCount)
            .HasDefaultValue(0)
            .IsRequired();

        builder.Property(en => en.LastError)
            .HasColumnType("varchar(300)")
            .HasMaxLength(300);

        builder.Property(en => en.CreatedAt)
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .IsRequired();

        builder.Property(en => en.SentAt)
            .HasColumnType("timestamp with time zone");

        // Technical Corrections Addendum 2.5: idempotent daily reminder & hold notifications
        builder.HasIndex(en => new { en.LoanItemId, en.ReminderDate })
            .IsUnique()
            .HasFilter("\"Type\" = 'OverdueReminder' AND \"ReminderDate\" IS NOT NULL")
            .HasDatabaseName("UX_EmailNotifications_OverdueReminderDate");

        builder.HasIndex(en => new { en.ReservationId, en.Type })
            .IsUnique()
            .HasFilter("\"Type\" IN ('HoldAvailable', 'HoldExpired')")
            .HasDatabaseName("UX_EmailNotifications_HoldType");

        builder.HasOne(en => en.Member)
            .WithMany(m => m.EmailNotifications)
            .HasForeignKey(en => en.MemberId)
            .HasConstraintName("FK_EmailNotifications_Members")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(en => en.LoanItem)
            .WithMany(li => li.EmailNotifications)
            .HasForeignKey(en => en.LoanItemId)
            .HasConstraintName("FK_EmailNotifications_LoanItems")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(en => en.Reservation)
            .WithMany(r => r.EmailNotifications)
            .HasForeignKey(en => en.ReservationId)
            .HasConstraintName("FK_EmailNotifications_Reservations")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
