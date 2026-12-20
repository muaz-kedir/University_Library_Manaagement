using Library.Domain.Constants;
using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Data.Configurations;

public class MemberStatusHistoryConfiguration : IEntityTypeConfiguration<MemberStatusHistory>
{
    public void Configure(EntityTypeBuilder<MemberStatusHistory> builder)
    {
        builder.ToTable("MemberStatusHistory", "public", t =>
        {
            t.HasCheckConstraint("CK_MemberStatusHistory_OldStatus", "\"OldStatus\" IN ('Active', 'Suspended', 'Inactive')");
            t.HasCheckConstraint("CK_MemberStatusHistory_NewStatus", "\"NewStatus\" IN ('Active', 'Suspended', 'Inactive')");
            t.HasCheckConstraint("CK_MemberStatusHistory_Changed", "\"NewStatus\" <> \"OldStatus\"");
        });

        builder.HasKey(h => h.HistoryId)
            .HasName("PK_MemberStatusHistory");

        builder.Property(h => h.HistoryId)
            .ValueGeneratedOnAdd();

        builder.Property(h => h.OldStatus)
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(h => h.NewStatus)
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(h => h.Reason)
            .HasColumnType("varchar(300)")
            .HasMaxLength(300)
            .IsRequired();

        builder.Property(h => h.ChangedAt)
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .IsRequired();

        builder.HasOne(h => h.Member)
            .WithMany(m => m.StatusHistory)
            .HasForeignKey(h => h.MemberId)
            .HasConstraintName("FK_MemberStatusHistory_Members")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(h => h.ChangedByStaff)
            .WithMany(s => s.MemberStatusChanges)
            .HasForeignKey(h => h.ChangedBy)
            .HasConstraintName("FK_MemberStatusHistory_StaffUsers")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
