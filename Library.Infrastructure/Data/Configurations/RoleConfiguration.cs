using Library.Domain.Constants;
using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Data.Configurations;

public class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("Roles", "public", t =>
        {
            t.HasCheckConstraint("CK_Roles_RoleName", "\"RoleName\" IN ('Manager', 'Assistant')");
        });

        builder.HasKey(r => r.RoleId)
            .HasName("PK_Roles");

        builder.Property(r => r.RoleId)
            .ValueGeneratedOnAdd();

        builder.Property(r => r.RoleName)
            .HasColumnType("varchar(30)")
            .HasMaxLength(30)
            .IsRequired();

        builder.HasIndex(r => r.RoleName)
            .IsUnique()
            .HasDatabaseName("UQ_Roles_RoleName");
    }
}
