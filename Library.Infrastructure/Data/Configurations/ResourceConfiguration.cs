using Library.Domain.Constants;
using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Data.Configurations;

public class ResourceConfiguration : IEntityTypeConfiguration<Resource>
{
    public void Configure(EntityTypeBuilder<Resource> builder)
    {
        builder.ToTable("Resources", "public", t =>
        {
            t.HasCheckConstraint("CK_Resources_PublicationYear", "\"PublicationYear\" BETWEEN 1000 AND 9999");
            t.HasCheckConstraint("CK_Resources_Status", "\"Status\" IN ('Active', 'Archived')");
            t.HasCheckConstraint("CK_Resources_ArchivedAt", "\"Status\" <> 'Archived' OR \"ArchivedAt\" IS NOT NULL");
        });

        builder.HasKey(r => r.ResourceId)
            .HasName("PK_Resources");

        builder.Property(r => r.ResourceId)
            .ValueGeneratedOnAdd();

        builder.Property(r => r.Title)
            .HasColumnType("varchar(250)")
            .HasMaxLength(250)
            .IsRequired();

        builder.Property(r => r.PublicationYear)
            .IsRequired();

        builder.Property(r => r.Publisher)
            .HasColumnType("varchar(150)")
            .HasMaxLength(150);

        builder.Property(r => r.IsbnIssn)
            .HasColumnType("varchar(20)")
            .HasMaxLength(20);

        builder.Property(r => r.ShelfLocation)
            .HasColumnType("varchar(50)")
            .HasMaxLength(50);

        builder.Property(r => r.CoverImagePath)
            .HasColumnType("varchar(260)")
            .HasMaxLength(260);

        builder.Property(r => r.Status)
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .HasDefaultValue(DomainConstants.ResourceStatuses.Active)
            .IsRequired();

        builder.Property(r => r.ArchivedAt)
            .HasColumnType("timestamp with time zone");

        builder.Property(r => r.CreatedAt)
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .IsRequired();

        builder.Property(r => r.UpdatedAt)
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .IsRequired();

        builder.HasOne(r => r.ResourceType)
            .WithMany(rt => rt.Resources)
            .HasForeignKey(r => r.ResourceTypeId)
            .HasConstraintName("FK_Resources_ResourceTypes")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.SubjectCategory)
            .WithMany(sc => sc.Resources)
            .HasForeignKey(r => r.SubjectCategoryId)
            .HasConstraintName("FK_Resources_SubjectCategories")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
