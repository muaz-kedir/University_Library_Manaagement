using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Library.Infrastructure.Data;

public class LibraryDbContext : DbContext
{
    public LibraryDbContext(DbContextOptions<LibraryDbContext> options) : base(options)
    {
    }

    // Access and system configuration (3 tables)
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<StaffUser> StaffUsers => Set<StaffUser>();
    public DbSet<LibrarySettings> LibrarySettings => Set<LibrarySettings>();

    // Resource catalog (6 tables)
    public DbSet<ResourceType> ResourceTypes => Set<ResourceType>();
    public DbSet<SubjectCategory> SubjectCategories => Set<SubjectCategory>();
    public DbSet<Author> Authors => Set<Author>();
    public DbSet<Resource> Resources => Set<Resource>();
    public DbSet<ResourceAuthor> ResourceAuthors => Set<ResourceAuthor>();
    public DbSet<Copy> Copies => Set<Copy>();

    // Member management (3 tables)
    public DbSet<MemberCategory> MemberCategories => Set<MemberCategory>();
    public DbSet<Member> Members => Set<Member>();
    public DbSet<MemberStatusHistory> MemberStatusHistory => Set<MemberStatusHistory>();

    // Circulation and notifications (6 tables)
    public DbSet<Loan> Loans => Set<Loan>();
    public DbSet<LoanItem> LoanItems => Set<LoanItem>();
    public DbSet<RenewalRequest> RenewalRequests => Set<RenewalRequest>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<CopyResolution> CopyResolutions => Set<CopyResolution>();
    public DbSet<EmailNotification> EmailNotifications => Set<EmailNotification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("public");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LibraryDbContext).Assembly);
    }
}
