using Library.Application.Interfaces;
using Library.Infrastructure.Data;
using Library.Infrastructure.Services;
using Library.Infrastructure.BackgroundJobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Library.Infrastructure;

/// <summary>
/// Registers PostgreSQL persistence (EF Core 8 + Npgsql), database health checks,
/// JWT token generation, authentication, staff management, and core infrastructure services.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
        services.Configure<SmtpOptions>(configuration.GetSection(SmtpOptions.SectionName));
        services.AddSingleton<IEmailSender, SmtpEmailSender>();

        services.Configure<JwtTokenSettings>(configuration.GetSection(JwtTokenSettings.SectionName));
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddScoped<IStaffManagementService, StaffManagementService>();
        services.AddScoped<ILibrarySettingsService, LibrarySettingsService>();
        services.AddScoped<IResourceTypeService, ResourceTypeService>();
        services.AddScoped<ISubjectCategoryService, SubjectCategoryService>();
        services.AddScoped<IMemberCategoryService, MemberCategoryService>();
        services.AddScoped<IPublicCatalogService, PublicCatalogService>();
        services.AddScoped<IAuthorService, AuthorService>();
        services.AddScoped<IResourceService, ResourceService>();
        services.AddScoped<ICopyService, CopyService>();
        services.AddScoped<ICopyResolutionService, CopyResolutionService>();
        services.AddScoped<IMemberService, MemberService>();
        services.AddScoped<ILoanService, LoanService>();
        services.AddScoped<IRenewalService, RenewalService>();
        services.AddScoped<IReturnService, ReturnService>();
        services.AddScoped<IReservationService, ReservationService>();
        services.AddScoped<IReservationAllocationService, ReservationAllocationService>();
        services.AddScoped<INotificationService, NotificationDeliveryService>();
        services.AddScoped<IOverdueProcessingService, OverdueProcessingService>();
        services.AddHostedService<ReservationExpiryJob>();
        services.AddHostedService<OverdueProcessingJob>();
        services.AddHostedService<NotificationDispatchJob>();

        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddDbContext<LibraryDbContext>(options =>
                options.UseNpgsql(connectionString, npgsql =>
                {
                    npgsql.MigrationsAssembly(typeof(LibraryDbContext).Assembly.FullName);
                }));

            services.AddHealthChecks()
                .AddDbContextCheck<LibraryDbContext>(
                    name: "postgresql",
                    tags: ["ready"]);
        }
        else
        {
            services.AddHealthChecks();
        }

        return services;
    }
}
