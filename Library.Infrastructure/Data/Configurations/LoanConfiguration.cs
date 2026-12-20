using Library.Domain.Constants;
using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Data.Configurations;

public class LoanConfiguration : IEntityTypeConfiguration<Loan>
{
    public void Configure(EntityTypeBuilder<Loan> builder)
    {
        builder.ToTable("Loans", "public");

        builder.HasKey(l => l.LoanId)
            .HasName("PK_Loans");

        builder.Property(l => l.LoanId)
            .ValueGeneratedOnAdd();

        builder.Property(l => l.CheckoutAt)
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .IsRequired();

        builder.HasOne(l => l.Member)
            .WithMany(m => m.Loans)
            .HasForeignKey(l => l.MemberId)
            .HasConstraintName("FK_Loans_Members")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(l => l.CheckedOutByStaff)
            .WithMany(s => s.CheckedOutLoans)
            .HasForeignKey(l => l.CheckedOutBy)
            .HasConstraintName("FK_Loans_StaffUsers")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
