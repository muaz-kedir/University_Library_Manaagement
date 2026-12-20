using Library.Domain.Constants;
using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Data.Configurations;

public class StaffUserConfiguration : IEntityTypeConfiguration<StaffUser>
{
    public void Configure(EntityTypeBuilder<StaffUser> builder)
    {
        builder.ToTable("StaffUsers", "public", t =>
        {
            t.HasCheckConstraint("CK_StaffUsers_AccountStatus", "\"AccountStatus\" IN ('Active', 'Inactive')");
        });

        builder.HasKey(s => s.StaffId)
            .HasName("PK_StaffUsers");

        builder.Property(s => s.StaffId)
            .ValueGeneratedOnAdd();

        builder.Property(s => s.FullName)
            .HasColumnType("varchar(100)")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(s => s.Username)
            .HasColumnType("varchar(50)")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(s => s.Email)
            .HasColumnType("varchar(150)")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(s => s.PasswordHash)
            .HasColumnType("varchar(255)")
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(s => s.AccountStatus)
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .HasDefaultValue(DomainConstants.AccountStatuses.Active)
            .IsRequired();

        builder.Property(s => s.CreatedAt)
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .IsRequired();

        builder.HasIndex(s => s.Username)
            .IsUnique()
            .HasDatabaseName("UQ_StaffUsers_Username");

        builder.HasOne(s => s.Role)
            .WithMany(r => r.StaffUsers)
            .HasForeignKey(s => s.RoleId)
            .HasConstraintName("FK_StaffUsers_Roles")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
