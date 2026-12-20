using Library.Domain.Constants;
using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Data.Configurations;

public class RenewalRequestConfiguration : IEntityTypeConfiguration<RenewalRequest>
{
    public void Configure(EntityTypeBuilder<RenewalRequest> builder)
    {
        builder.ToTable("RenewalRequests", "public", t =>
        {
            t.HasCheckConstraint("CK_RenewalRequests_Decision", "\"Decision\" IN ('Approved', 'Rejected')");
            t.HasCheckConstraint(
                "CK_RenewalRequests_RejectionReason",
                "\"Decision\" <> 'Rejected' OR \"RejectionReason\" IS NOT NULL");
            t.HasCheckConstraint(
                "CK_RenewalRequests_NewDueDate",
                "\"Decision\" <> 'Approved' OR \"NewDueDate\" IS NOT NULL");
        });

        builder.HasKey(rr => rr.RenewalId)
            .HasName("PK_RenewalRequests");

        builder.Property(rr => rr.RenewalId)
            .ValueGeneratedOnAdd();

        builder.Property(rr => rr.RequestedAt)
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .IsRequired();

        builder.Property(rr => rr.Decision)
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(rr => rr.RejectionReason)
            .HasColumnType("varchar(200)")
            .HasMaxLength(200);

        builder.Property(rr => rr.OldDueDate)
            .HasColumnType("date")
            .IsRequired();

        builder.Property(rr => rr.NewDueDate)
            .HasColumnType("date");

        builder.HasOne(rr => rr.LoanItem)
            .WithMany(li => li.RenewalRequests)
            .HasForeignKey(rr => rr.LoanItemId)
            .HasConstraintName("FK_RenewalRequests_LoanItems")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(rr => rr.ProcessedByStaff)
            .WithMany(s => s.ProcessedRenewals)
            .HasForeignKey(rr => rr.ProcessedBy)
            .HasConstraintName("FK_RenewalRequests_StaffUsers")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
