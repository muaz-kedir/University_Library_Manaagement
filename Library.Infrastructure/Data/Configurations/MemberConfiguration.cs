using Library.Domain.Constants;
using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Data.Configurations;

public class MemberConfiguration : IEntityTypeConfiguration<Member>
{
    public void Configure(EntityTypeBuilder<Member> builder)
    {
        builder.ToTable("Members", "public", t =>
        {
            // Technical Corrections Addendum 2.1
            t.HasCheckConstraint("CK_Members_IdType", "\"IdType\" IN ('University', 'National')");
            t.HasCheckConstraint("CK_Members_Status", "\"Status\" IN ('Active', 'Suspended', 'Inactive')");
        });

        builder.HasKey(m => m.MemberId)
            .HasName("PK_Members");

        builder.Property(m => m.MemberId)
            .ValueGeneratedOnAdd();

        // Technical Corrections Addendum 2.1
        builder.Property(m => m.IdType)
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(m => m.IdNumber)
            .HasColumnType("varchar(30)")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(m => m.FullName)
            .HasColumnType("varchar(100)")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(m => m.Email)
            .HasColumnType("varchar(150)")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(m => m.Phone)
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(m => m.Status)
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .HasDefaultValue(DomainConstants.MemberStatuses.Active)
            .IsRequired();

        builder.Property(m => m.RegisteredAt)
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .IsRequired();

        // Technical Corrections Addendum 2.1: composite uniqueness replaces global IdNumber UQ
        builder.HasIndex(m => new { m.IdType, m.IdNumber })
            .IsUnique()
            .HasDatabaseName("UX_Members_IdType_IdNumber");

        builder.HasOne(m => m.MemberCategory)
            .WithMany(mc => mc.Members)
            .HasForeignKey(m => m.MemberCategoryId)
            .HasConstraintName("FK_Members_MemberCategories")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
