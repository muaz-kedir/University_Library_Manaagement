using Library.Domain.Constants;
using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Data.Configurations;

public class SubjectCategoryConfiguration : IEntityTypeConfiguration<SubjectCategory>
{
    public void Configure(EntityTypeBuilder<SubjectCategory> builder)
    {
        builder.ToTable("SubjectCategories", "public");

        builder.HasKey(sc => sc.SubjectCategoryId)
            .HasName("PK_SubjectCategories");

        builder.Property(sc => sc.SubjectCategoryId)
            .ValueGeneratedOnAdd();

        builder.Property(sc => sc.SubjectName)
            .HasColumnType("varchar(80)")
            .HasMaxLength(80)
            .IsRequired();

        builder.Property(sc => sc.IsActive)
            .HasColumnType("boolean")
            .HasDefaultValue(true)
            .IsRequired();

        builder.HasIndex(sc => sc.SubjectName)
            .IsUnique()
            .HasDatabaseName("UQ_SubjectCategories_SubjectName");
    }
}
