using Library.Domain.Constants;
using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Data.Configurations;

public class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.ToTable("Reservations", "public", t =>
        {
            t.HasCheckConstraint(
                "CK_Reservations_Status",
                "\"Status\" IN ('Waiting', 'Allocated', 'Collected', 'Expired', 'Cancelled')");

            t.HasCheckConstraint(
                "CK_Reservations_DeadlineAfterAlloc",
                "\"CollectionDeadline\" IS NULL OR (\"AllocatedAt\" IS NOT NULL AND \"CollectionDeadline\" > \"AllocatedAt\")");

            // Technical Corrections Addendum 2.3: status-dependent nullability
            t.HasCheckConstraint(
                "CK_Reservations_StatusConsistency",
                "(\"Status\" = 'Waiting' AND \"AllocatedCopyId\" IS NULL AND \"AllocatedAt\" IS NULL AND \"CollectionDeadline\" IS NULL AND \"LoanItemId\" IS NULL AND \"ClosedAt\" IS NULL AND \"CancelReason\" IS NULL) OR " +
                "(\"Status\" = 'Allocated' AND \"AllocatedCopyId\" IS NOT NULL AND \"AllocatedAt\" IS NOT NULL AND \"CollectionDeadline\" IS NOT NULL AND \"LoanItemId\" IS NULL AND \"ClosedAt\" IS NULL AND \"CancelReason\" IS NULL) OR " +
                "(\"Status\" = 'Collected' AND \"LoanItemId\" IS NOT NULL AND \"ClosedAt\" IS NOT NULL AND \"CancelReason\" IS NULL) OR " +
                "(\"Status\" = 'Expired' AND \"LoanItemId\" IS NULL AND \"ClosedAt\" IS NOT NULL AND \"CancelReason\" IS NULL) OR " +
                "(\"Status\" = 'Cancelled' AND \"LoanItemId\" IS NULL AND \"ClosedAt\" IS NOT NULL AND \"CancelReason\" IS NOT NULL)");
        });

        builder.HasKey(r => r.ReservationId)
            .HasName("PK_Reservations");

        builder.Property(r => r.ReservationId)
            .ValueGeneratedOnAdd();

        builder.Property(r => r.CreatedAt)
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .IsRequired();

        builder.Property(r => r.Status)
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .HasDefaultValue(DomainConstants.ReservationStatuses.Waiting)
            .IsRequired();

        builder.Property(r => r.AllocatedAt)
            .HasColumnType("timestamp with time zone");

        builder.Property(r => r.CollectionDeadline)
            .HasColumnType("timestamp with time zone");

        builder.Property(r => r.CancelReason)
            .HasColumnType("varchar(200)")
            .HasMaxLength(200);

        builder.Property(r => r.ClosedAt)
            .HasColumnType("timestamp with time zone");

        // One active reservation (Waiting/Allocated) per member and resource (BR-16)
        builder.HasIndex(r => new { r.ResourceId, r.MemberId })
            .IsUnique()
            .HasFilter("\"Status\" IN ('Waiting', 'Allocated')")
            .HasDatabaseName("UX_Reservations_ActiveMemberResource");

        // Technical Corrections Addendum 2.3: 1:0..1 Reservation -> LoanItem
        builder.HasIndex(r => r.LoanItemId)
            .IsUnique()
            .HasFilter("\"LoanItemId\" IS NOT NULL")
            .HasDatabaseName("UX_Reservations_LoanItemId");

        // Technical Corrections Addendum 2.3: exclusive active allocation per copy
        builder.HasIndex(r => r.AllocatedCopyId)
            .IsUnique()
            .HasFilter("\"Status\" = 'Allocated' AND \"AllocatedCopyId\" IS NOT NULL")
            .HasDatabaseName("UX_Reservations_AllocatedCopyId");

        builder.HasOne(r => r.Resource)
            .WithMany(res => res.Reservations)
            .HasForeignKey(r => r.ResourceId)
            .HasConstraintName("FK_Reservations_Resources")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Member)
            .WithMany(m => m.Reservations)
            .HasForeignKey(r => r.MemberId)
            .HasConstraintName("FK_Reservations_Members")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.CreatedByStaff)
            .WithMany(s => s.CreatedReservations)
            .HasForeignKey(r => r.CreatedBy)
            .HasConstraintName("FK_Reservations_StaffUsers")
            .OnDelete(DeleteBehavior.Restrict);

        // No cascade delete to preserve reservation history (BR-33)
        builder.HasOne(r => r.AllocatedCopy)
            .WithMany(c => c.AllocatedReservations)
            .HasForeignKey(r => r.AllocatedCopyId)
            .HasConstraintName("FK_Reservations_Copies")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.LoanItem)
            .WithOne(li => li.FulfilledReservation)
            .HasForeignKey<Reservation>(r => r.LoanItemId)
            .HasConstraintName("FK_Reservations_LoanItems")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
