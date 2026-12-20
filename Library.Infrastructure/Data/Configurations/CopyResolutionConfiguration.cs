using Library.Domain.Constants;
using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Data.Configurations;

public class CopyResolutionConfiguration : IEntityTypeConfiguration<CopyResolution>
{
    public void Configure(EntityTypeBuilder<CopyResolution> builder)
    {
        builder.ToTable("CopyResolutions", "public", t =>
        {
            t.HasCheckConstraint(
                "CK_CopyResolutions_CopyStatusBefore",
                "\"CopyStatusBefore\" IN ('Damaged', 'Lost')");
            t.HasCheckConstraint(
                "CK_CopyResolutions_Decision",
                "\"Decision\" IN ('Repair', 'Replace', 'Write-off')");
            t.HasCheckConstraint(
                "CK_CopyResolutions_RepairOnlyDamaged",
                "\"Decision\" <> 'Repair' OR \"CopyStatusBefore\" = 'Damaged'");
            t.HasCheckConstraint(
                "CK_CopyResolutions_ReplaceOnlyLost",
                "\"Decision\" <> 'Replace' OR \"CopyStatusBefore\" = 'Lost'");
            t.HasCheckConstraint(
                "CK_CopyResolutions_ReplacementCopy",
                "(\"Decision\" = 'Replace' AND \"ReplacementCopyId\" IS NOT NULL) OR (\"Decision\" <> 'Replace' AND \"ReplacementCopyId\" IS NULL)");
        });

        builder.HasKey(cr => cr.ResolutionId)
            .HasName("PK_CopyResolutions");

        builder.Property(cr => cr.ResolutionId)
            .ValueGeneratedOnAdd();

        builder.Property(cr => cr.CopyStatusBefore)
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(cr => cr.Decision)
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(cr => cr.Reason)
            .HasColumnType("varchar(300)")
            .HasMaxLength(300)
            .IsRequired();

        builder.Property(cr => cr.ResolvedAt)
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .IsRequired();

        // Technical Corrections Addendum 2.4
        builder.HasIndex(cr => cr.ReplacementCopyId)
            .IsUnique()
            .HasFilter("\"ReplacementCopyId\" IS NOT NULL")
            .HasDatabaseName("UX_CopyResolutions_ReplacementCopyId");

        // No cascade delete to preserve resolution history (BR-33)
        builder.HasOne(cr => cr.Copy)
            .WithMany(c => c.Resolutions)
            .HasForeignKey(cr => cr.CopyId)
            .HasConstraintName("FK_CopyResolutions_Copies")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(cr => cr.ReplacementCopy)
            .WithOne(c => c.ReplacedByResolution)
            .HasForeignKey<CopyResolution>(cr => cr.ReplacementCopyId)
            .HasConstraintName("FK_CopyResolutions_ReplacementCopies")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(cr => cr.ResolvedByStaff)
            .WithMany(s => s.CopyResolutions)
            .HasForeignKey(cr => cr.ResolvedBy)
            .HasConstraintName("FK_CopyResolutions_StaffUsers")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
