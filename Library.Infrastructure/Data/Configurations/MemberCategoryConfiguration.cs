using Library.Domain.Constants;
using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Data.Configurations;

public class MemberCategoryConfiguration : IEntityTypeConfiguration<MemberCategory>
{
    public void Configure(EntityTypeBuilder<MemberCategory> builder)
    {
        builder.ToTable("MemberCategories", "public", t =>
        {
            t.HasCheckConstraint("CK_MemberCategories_IdType", "\"IdType\" IN ('University', 'National')");
            t.HasCheckConstraint("CK_MemberCategories_MaxLoans", "\"MaxLoans\" >= 1");
            t.HasCheckConstraint("CK_MemberCategories_LoanDurationDays", "\"LoanDurationDays\" >= 1");
            t.HasCheckConstraint("CK_MemberCategories_MaxRenewals", "\"MaxRenewals\" >= 0");
        });

        builder.HasKey(mc => mc.MemberCategoryId)
            .HasName("PK_MemberCategories");

        builder.Property(mc => mc.MemberCategoryId)
            .ValueGeneratedOnAdd();

        builder.Property(mc => mc.CategoryName)
            .HasColumnType("varchar(50)")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(mc => mc.IdType)
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(mc => mc.MaxLoans)
            .IsRequired();

        builder.Property(mc => mc.LoanDurationDays)
            .IsRequired();

        builder.Property(mc => mc.MaxRenewals)
            .IsRequired();

        builder.Property(mc => mc.RenewalAllowed)
            .HasColumnType("boolean")
            .HasDefaultValue(true)
            .IsRequired();

        builder.HasIndex(mc => mc.CategoryName)
            .IsUnique()
            .HasDatabaseName("UQ_MemberCategories_CategoryName");
    }
}
