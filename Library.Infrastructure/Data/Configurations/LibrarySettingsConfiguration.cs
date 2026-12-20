using Library.Domain.Constants;
using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Data.Configurations;

public class LibrarySettingsConfiguration : IEntityTypeConfiguration<LibrarySettings>
{
    public void Configure(EntityTypeBuilder<LibrarySettings> builder)
    {
        builder.ToTable("LibrarySettings", "public", t =>
        {
            t.HasCheckConstraint("CK_LibrarySettings_SettingId", "\"SettingId\" = 1");
            t.HasCheckConstraint("CK_LibrarySettings_CollectionPeriodHours", "\"CollectionPeriodHours\" >= 1");
        });

        builder.HasKey(ls => ls.SettingId)
            .HasName("PK_LibrarySettings");

        builder.Property(ls => ls.SettingId)
            .ValueGeneratedNever();

        builder.Property(ls => ls.CollectionPeriodHours)
            .HasColumnName("CollectionPeriodHours")
            .HasDefaultValue(DomainConstants.DefaultCollectionPeriodHours)
            .IsRequired();

        builder.Property(ls => ls.UpdatedAt)
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .IsRequired();

        builder.HasOne(ls => ls.UpdatedByStaff)
            .WithMany(s => s.UpdatedSettings)
            .HasForeignKey(ls => ls.UpdatedBy)
            .HasConstraintName("FK_LibrarySettings_StaffUsers")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
