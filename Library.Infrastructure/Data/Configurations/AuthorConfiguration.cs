using Library.Domain.Constants;
using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Data.Configurations;

public class AuthorConfiguration : IEntityTypeConfiguration<Author>
{
    public void Configure(EntityTypeBuilder<Author> builder)
    {
        builder.ToTable("Authors", "public");

        builder.HasKey(a => a.AuthorId)
            .HasName("PK_Authors");

        builder.Property(a => a.AuthorId)
            .ValueGeneratedOnAdd();

        builder.Property(a => a.FullName)
            .HasColumnType("varchar(150)")
            .HasMaxLength(150)
            .IsRequired();
    }
}
