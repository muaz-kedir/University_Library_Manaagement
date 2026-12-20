using System.Reflection;
using System.Text;
using Library.Api.Filters;
using Library.Api.Middleware;
using Library.Application.Interfaces;
using Library.Domain.Constants;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Security.Claims;

namespace Library.Api.Extensions;

/// <summary>
/// Centralized registration for ASP.NET Core presentation infrastructure:
/// controllers, validation, ProblemDetails exception handling, JWT Bearer,
/// role policies, CORS, and Swagger/OpenAPI v1.
/// </summary>
public static class PresentationServiceCollectionExtensions
{
    public static IServiceCollection AddPresentation(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.Configure<RouteOptions>(options =>
        {
            options.LowercaseUrls = true;
        });

        services.AddControllers(options =>
        {
            options.Filters.Add<FluentValidationFilter>();
        })
        .ConfigureApiBehaviorOptions(options =>
        {
            options.InvalidModelStateResponseFactory = context =>
            {
                var problem = new ValidationProblemDetails(context.ModelState)
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Validation Failed",
                    Detail = "One or more validation errors occurred.",
                    Type = "https://httpstatuses.com/400",
                    Instance = context.HttpContext.Request.Path
                };
                problem.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
                if (context.HttpContext.Items.TryGetValue(CorrelationIdMiddleware.HeaderName, out var cid) && cid is not null)
                {
                    problem.Extensions["correlationId"] = cid.ToString();
                }

                return new BadRequestObjectResult(problem)
                {
                    ContentTypes = { "application/problem+json" }
                };
            };
        });

        services.AddProblemDetails();
        services.AddExceptionHandler<GlobalExceptionHandler>();

        ConfigureJwtAuthentication(services, configuration, environment);
        ConfigureAuthorizationPolicies(services);
        ConfigureCors(services, configuration);
        ConfigureSwagger(services);

        return services;
    }

    private static void ConfigureJwtAuthentication(
        IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var jwtSection = configuration.GetSection(JwtOptions.SectionName);
        services.Configure<JwtOptions>(jwtSection);
        var jwtOptions = jwtSection.Get<JwtOptions>() ?? new JwtOptions();

        var authBuilder = services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        });

        // In Production, refuse to silently boot without a valid signing key if JWT is configured improperly.
        // In Development/Testing, allow configuring Jwt:SecretKey via user-secrets or environment variables
        // without hardcoding a secret in source control.
        if (jwtOptions.HasValidSigningKey)
        {
            var validationErrors = jwtOptions.ValidateForAuthentication();
            if (validationErrors.Count > 0)
            {
                throw new InvalidOperationException(
                    $"Invalid JWT configuration: {string.Join(" ", validationErrors)}");
            }

            authBuilder.AddJwtBearer(options =>
            {
                options.RequireHttpsMetadata = !environment.IsDevelopment();
                options.SaveToken = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtOptions.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SecretKey)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(1),
                    RoleClaimType = ClaimTypes.Role,
                    NameClaimType = ClaimTypes.Name
                };
                options.Events = BuildActiveStaffJwtEvents();
            });
        }
        else
        {
            authBuilder.AddJwtBearer(options =>
            {
                options.RequireHttpsMetadata = !environment.IsDevelopment();
                options.SaveToken = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateIssuerSigningKey = true,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(1)
                };
                options.Events = BuildActiveStaffJwtEvents();
            });
        }
    }

    private static void ConfigureAuthorizationPolicies(IServiceCollection services)
    {
        services.AddAuthorizationBuilder()
            .AddPolicy(AuthorizationPolicies.StaffOnly, policy =>
                policy.RequireAuthenticatedUser()
                      .RequireRole(DomainConstants.RoleNames.Manager, DomainConstants.RoleNames.Assistant))
            .AddPolicy(AuthorizationPolicies.ManagerOnly, policy =>
                policy.RequireAuthenticatedUser()
                      .RequireRole(DomainConstants.RoleNames.Manager));
    }

    private static void ConfigureCors(IServiceCollection services, IConfiguration configuration)
    {
        var corsSection = configuration.GetSection(CorsOptions.SectionName);
        services.Configure<CorsOptions>(corsSection);
        var corsOptions = corsSection.Get<CorsOptions>() ?? new CorsOptions();

        var origins = corsOptions.AllowedOrigins
            .Where(o => !string.IsNullOrWhiteSpace(o))
            .Select(o => o.Trim().TrimEnd('/'))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        services.AddCors(options =>
        {
            options.AddPolicy(CorsOptions.PolicyName, policy =>
            {
                if (origins.Length > 0)
                {
                    policy.WithOrigins(origins)
                          .AllowAnyHeader()
                          .AllowAnyMethod()
                          .AllowCredentials()
                          .WithExposedHeaders(CorrelationIdMiddleware.HeaderName);
                }
                else
                {
                    // Deny cross-origin access by default when no explicit origins are configured.
                    policy.WithOrigins(Array.Empty<string>());
                }
            });
        });
    }

    private static void ConfigureSwagger(IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "University Library Management System API",
                Version = "v1",
                Description = "REST API foundation for Haramaya University Library Management System (ASP.NET Core .NET 8, EF Core 8, PostgreSQL 16)."
            });

            var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
            var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
            if (File.Exists(xmlPath))
            {
                options.IncludeXmlComments(xmlPath);
            }

            var bearerScheme = new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Description = "Enter JWT Bearer token (staff endpoints only; public catalog requires no token).",
                In = ParameterLocation.Header,
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = JwtBearerDefaults.AuthenticationScheme
                }
            };

            options.AddSecurityDefinition(JwtBearerDefaults.AuthenticationScheme, bearerScheme);
            options.OperationFilter<AuthorizeOperationFilter>();
        });
    }

    /// <summary>
    /// Validates on every authenticated request that the token's staff account still exists,
    /// remains Active, and holds the same role (enforcing deactivation/demotion immediately).
    /// </summary>
    private static JwtBearerEvents BuildActiveStaffJwtEvents()
    {
        return new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var staffIdClaim = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                var roleClaim = context.Principal?.FindFirstValue(ClaimTypes.Role);

                if (!int.TryParse(staffIdClaim, out var staffId) || string.IsNullOrWhiteSpace(roleClaim))
                {
                    context.Fail("Invalid authentication token claims.");
                    return;
                }

                var authService = context.HttpContext.RequestServices.GetRequiredService<IAuthenticationService>();
                var check = await authService.ValidateActiveTokenAsync(
                    staffId,
                    roleClaim,
                    context.HttpContext.RequestAborted);

                if (!check.IsValid)
                {
                    context.Fail(check.Reason ?? "Staff account is inactive or unauthorized.");
                }
            }
        };
    }
}
