using Library.Domain.Constants;
using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Data.Configurations;

public class CopyConfiguration : IEntityTypeConfiguration<Copy>
{
    public void Configure(EntityTypeBuilder<Copy> builder)
    {
        builder.ToTable("Copies", "public", t =>
        {
            t.HasCheckConstraint(
                "CK_Copies_Status",
                "\"Status\" IN ('Available', 'Borrowed', 'Reserved', 'Damaged', 'Lost', 'Archived')");
        });

        builder.HasKey(c => c.CopyId)
            .HasName("PK_Copies");

        builder.Property(c => c.CopyId)
            .ValueGeneratedOnAdd();

        builder.Property(c => c.Barcode)
            .HasColumnType("varchar(50)")
            .HasMaxLength(50);

        builder.Property(c => c.Status)
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .HasDefaultValue(DomainConstants.CopyStatuses.Available)
            .IsRequired();

        builder.Property(c => c.Notes)
            .HasColumnType("varchar(300)")
            .HasMaxLength(300);

        builder.Property(c => c.CreatedAt)
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .IsRequired();

        builder.HasIndex(c => c.Barcode)
            .IsUnique()
            .HasFilter("\"Barcode\" IS NOT NULL")
            .HasDatabaseName("UX_Copies_Barcode");

        builder.HasOne(c => c.Resource)
            .WithMany(r => r.Copies)
            .HasForeignKey(c => c.ResourceId)
            .HasConstraintName("FK_Copies_Resources")
            .OnDelete(DeleteBehavior.Cascade);
    }
}
