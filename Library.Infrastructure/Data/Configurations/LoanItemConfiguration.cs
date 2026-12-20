using Library.Domain.Constants;
using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Data.Configurations;

public class LoanItemConfiguration : IEntityTypeConfiguration<LoanItem>
{
    public void Configure(EntityTypeBuilder<LoanItem> builder)
    {
        builder.ToTable("LoanItems", "public", t =>
        {
            t.HasCheckConstraint("CK_LoanItems_RenewalCount", "\"RenewalCount\" >= 0");
            t.HasCheckConstraint("CK_LoanItems_Status", "\"Status\" IN ('Active', 'Overdue', 'Closed')");
            t.HasCheckConstraint("CK_LoanItems_OverdueDays", "\"OverdueDays\" IS NULL OR \"OverdueDays\" >= 0");
            t.HasCheckConstraint(
                "CK_LoanItems_ReturnCondition",
                "\"ReturnCondition\" IS NULL OR \"ReturnCondition\" IN ('Good', 'Damaged', 'Lost/Missing')");
            t.HasCheckConstraint(
                "CK_LoanItems_ClosedConsistency",
                "(\"Status\" = 'Closed' AND \"ReturnedAt\" IS NOT NULL AND \"ReturnCondition\" IS NOT NULL AND \"OverdueDays\" IS NOT NULL) OR (\"Status\" <> 'Closed' AND \"ReturnedAt\" IS NULL AND \"ReturnCondition\" IS NULL AND \"OverdueDays\" IS NULL)");
            t.HasCheckConstraint(
                "CK_LoanItems_ReturnNote",
                "\"ReturnCondition\" IS NULL OR \"ReturnCondition\" = 'Good' OR \"ReturnNote\" IS NOT NULL");
        });

        builder.HasKey(li => li.LoanItemId)
            .HasName("PK_LoanItems");

        builder.Property(li => li.LoanItemId)
            .ValueGeneratedOnAdd();

        builder.Property(li => li.DueDate)
            .HasColumnType("date")
            .IsRequired();

        builder.Property(li => li.RenewalCount)
            .HasDefaultValue(0)
            .IsRequired();

        builder.Property(li => li.Status)
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .HasDefaultValue(DomainConstants.LoanItemStatuses.Active)
            .IsRequired();

        builder.Property(li => li.ReturnedAt)
            .HasColumnType("timestamp with time zone");

        builder.Property(li => li.ReturnCondition)
            .HasColumnType("varchar(20)")
            .HasMaxLength(20);

        builder.Property(li => li.ReturnNote)
            .HasColumnType("varchar(300)")
            .HasMaxLength(300);

        // At most one open loan item per physical copy (BR-11)
        builder.HasIndex(li => li.CopyId)
            .IsUnique()
            .HasFilter("\"Status\" <> 'Closed'")
            .HasDatabaseName("UX_LoanItems_OpenCopyId");

        builder.HasOne(li => li.Loan)
            .WithMany(l => l.LoanItems)
            .HasForeignKey(li => li.LoanId)
            .HasConstraintName("FK_LoanItems_Loans")
            .OnDelete(DeleteBehavior.Restrict);

        // No cascade delete to preserve loan history (BR-33)
        builder.HasOne(li => li.Copy)
            .WithMany(c => c.LoanItems)
            .HasForeignKey(li => li.CopyId)
            .HasConstraintName("FK_LoanItems_Copies")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(li => li.ReturnedByStaff)
            .WithMany(s => s.ReturnedLoanItems)
            .HasForeignKey(li => li.ReturnedBy)
            .HasConstraintName("FK_LoanItems_StaffUsers")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
