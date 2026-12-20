using Library.Domain.Constants;
using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Data.Configurations;

public class ResourceTypeConfiguration : IEntityTypeConfiguration<ResourceType>
{
    public void Configure(EntityTypeBuilder<ResourceType> builder)
    {
        builder.ToTable("ResourceTypes", "public");

        builder.HasKey(rt => rt.ResourceTypeId)
            .HasName("PK_ResourceTypes");

        builder.Property(rt => rt.ResourceTypeId)
            .ValueGeneratedOnAdd();

        builder.Property(rt => rt.TypeName)
            .HasColumnType("varchar(50)")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(rt => rt.IsActive)
            .HasColumnType("boolean")
            .HasDefaultValue(true)
            .IsRequired();

        builder.HasIndex(rt => rt.TypeName)
            .IsUnique()
            .HasDatabaseName("UQ_ResourceTypes_TypeName");
    }
}
