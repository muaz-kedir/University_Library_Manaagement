using Library.Domain.Constants;
using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Data.Configurations;

public class ResourceAuthorConfiguration : IEntityTypeConfiguration<ResourceAuthor>
{
    public void Configure(EntityTypeBuilder<ResourceAuthor> builder)
    {
        builder.ToTable("ResourceAuthors", "public", t =>
        {
            t.HasCheckConstraint("CK_ResourceAuthors_AuthorOrder", "\"AuthorOrder\" BETWEEN 0 AND 255");
        });

        builder.HasKey(ra => ra.ResourceAuthorId)
            .HasName("PK_ResourceAuthors");

        builder.Property(ra => ra.ResourceAuthorId)
            .ValueGeneratedOnAdd();

        builder.Property(ra => ra.AuthorOrder)
            .HasColumnType("smallint")
            .HasDefaultValue((byte)1)
            .IsRequired();

        builder.HasIndex(ra => new { ra.ResourceId, ra.AuthorId })
            .IsUnique()
            .HasDatabaseName("UQ_ResourceAuthors_Resource_Author");

        // Technical Corrections Addendum 2.2
        builder.HasIndex(ra => new { ra.ResourceId, ra.AuthorOrder })
            .IsUnique()
            .HasDatabaseName("UX_ResourceAuthors_Resource_AuthorOrder");

        builder.HasOne(ra => ra.Resource)
            .WithMany(r => r.ResourceAuthors)
            .HasForeignKey(ra => ra.ResourceId)
            .HasConstraintName("FK_ResourceAuthors_Resources")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ra => ra.Author)
            .WithMany(a => a.ResourceAuthors)
            .HasForeignKey(ra => ra.AuthorId)
            .HasConstraintName("FK_ResourceAuthors_Authors")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
