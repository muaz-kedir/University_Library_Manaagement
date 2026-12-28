using Library.Application.Interfaces;
using Library.Infrastructure.BackgroundJobs;
using Library.Infrastructure.Data;
using Library.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Library.Infrastructure;

/// <summary>
/// Registers PostgreSQL persistence (EF Core 8 + Npgsql), database health checks,
/// JWT token generation, authentication, staff management, MailKit SMTP, background jobs, and core services.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
        services.AddSingleton<IValidateOptions<SmtpOptions>, SmtpOptionsValidator>();
        services.AddOptions<SmtpOptions>()
            .Bind(configuration.GetSection(SmtpOptions.SectionName))
            .ValidateOnStart();
        services.Configure<BackgroundJobsOptions>(configuration.GetSection(BackgroundJobsOptions.SectionName));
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
        services.AddScoped<IOverdueQueryService, OverdueQueryService>();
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
