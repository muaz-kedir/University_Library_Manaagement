using System.Text.Json;
using FluentValidation;
using Library.Api.Extensions;
using Library.Api.Middleware;
using Library.Application;
using Library.Application.Exceptions;
using Library.Application.Interfaces;
using Library.Domain.Exceptions;
using Library.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Xunit;

namespace Library.Tests.Unit;

public class FoundationUnitTests
{
    private sealed class FakeHostEnvironment(string envName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = envName;
        public string ApplicationName { get; set; } = "Library.Api.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    [Fact]
    public void ApplicationAndInfrastructureServicesResolveCorrectly()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Host=localhost;Port=5434;Database=UniversityLibraryDB;Username=postgres;"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplication();
        services.AddInfrastructure(config);

        using var provider = services.BuildServiceProvider();
        var clock = provider.GetRequiredService<IClock>();
        var hasher = provider.GetRequiredService<IPasswordHasher>();

        Assert.Equal("Africa/Addis_Ababa", clock.LibraryTimeZone.Id);
        Assert.Equal(DateTimeKind.Utc, clock.UtcNow.Kind);

        var hash = hasher.Hash("UnitTest#Password1");
        Assert.NotEqual("UnitTest#Password1", hash);
        Assert.True(hasher.Verify("UnitTest#Password1", hash));
        Assert.False(hasher.Verify("WrongPassword", hash));
    }

    [Fact]
    public void JwtOptionsValidationRejectsWeakOrMissingConfiguration()
    {
        var invalid = new JwtOptions
        {
            Issuer = "",
            Audience = "",
            SecretKey = "short",
            ExpirationMinutes = 0
        };

        var errors = invalid.ValidateForAuthentication();
        Assert.Equal(4, errors.Count);

        var valid = new JwtOptions
        {
            Issuer = "HaramayaULMS",
            Audience = "HaramayaULMS.Staff",
            SecretKey = "0123456789abcdef0123456789abcdef",
            ExpirationMinutes = 60
        };
        Assert.Empty(valid.ValidateForAuthentication());
    }

    [Theory]
    [InlineData("validation", 400)]
    [InlineData("unauthorized", 401)]
    [InlineData("forbidden", 403)]
    [InlineData("notfound", 404)]
    [InlineData("conflict", 409)]
    [InlineData("domain", 409)]
    [InlineData("unexpected", 500)]
    public async Task GlobalExceptionHandlerReturnsExpectedProblemDetailsStatus(string caseName, int expectedStatus)
    {
        Exception ex = caseName switch
        {
            "validation" => new RequestValidationException("Title", "Title is required."),
            "unauthorized" => new UnauthorizedAppException("Invalid credentials."),
            "forbidden" => new ForbiddenException("Manager role required."),
            "notfound" => new NotFoundException("Resource not found."),
            "conflict" => new ConflictException("Duplicate barcode."),
            "domain" => new DomainException("Rule violated."),
            _ => new InvalidOperationException("Sensitive internal DB password=secret")
        };

        var handler = new GlobalExceptionHandler(
            NullLogger<GlobalExceptionHandler>.Instance,
            new FakeHostEnvironment("Production"));

        var context = new DefaultHttpContext();
        context.Request.Method = "POST";
        context.Request.Path = "/api/v1/test";
        context.Response.Body = new MemoryStream();
        context.Items[CorrelationIdMiddleware.HeaderName] = "corr-test-123";

        var handled = await handler.TryHandleAsync(context, ex, CancellationToken.None);
        Assert.True(handled);
        Assert.Equal(expectedStatus, context.Response.StatusCode);
        Assert.StartsWith("application/problem+json", context.Response.ContentType);

        context.Response.Body.Position = 0;
        var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
        using var doc = JsonDocument.Parse(body);
        Assert.Equal(expectedStatus, doc.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("corr-test-123", doc.RootElement.GetProperty("correlationId").GetString());
        Assert.True(doc.RootElement.TryGetProperty("traceId", out _));

        // Never leak internal exception text or stack trace in Production
        Assert.DoesNotContain("Sensitive internal DB", body);
        Assert.DoesNotContain("password=secret", body);
        Assert.DoesNotContain("StackTrace", body);

        if (caseName == "validation")
        {
            Assert.True(doc.RootElement.GetProperty("errors").TryGetProperty("Title", out _));
        }
    }

    [Fact]
    public async Task GlobalExceptionHandlerMapsPostgresUniqueViolationTo409WithoutLeakingSql()
    {
        var pgEx = new PostgresException(
            messageText: "duplicate key value violates unique constraint \"UX_Copies_Barcode\"",
            severity: "ERROR",
            invariantSeverity: "ERROR",
            sqlState: PostgresErrorCodes.UniqueViolation,
            detail: "Key (\"Barcode\")=(SECRET-123) already exists.");

        var dbEx = new DbUpdateException("Save failed", pgEx);
        var handler = new GlobalExceptionHandler(
            NullLogger<GlobalExceptionHandler>.Instance,
            new FakeHostEnvironment("Production"));

        var context = new DefaultHttpContext();
        context.Request.Method = "POST";
        context.Request.Path = "/api/v1/copies";
        context.Response.Body = new MemoryStream();

        await handler.TryHandleAsync(context, dbEx, CancellationToken.None);
        Assert.Equal(StatusCodes.Status409Conflict, context.Response.StatusCode);

        context.Response.Body.Position = 0;
        var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
        Assert.DoesNotContain("SECRET-123", body);
        Assert.DoesNotContain("UX_Copies_Barcode", body);
    }

    [Fact]
    public async Task FluentValidationExceptionMapsToValidationProblemDetails()
    {
        var fve = new ValidationException([new FluentValidation.Results.ValidationFailure("Email", "Valid email is required.")]);
        var handler = new GlobalExceptionHandler(
            NullLogger<GlobalExceptionHandler>.Instance,
            new FakeHostEnvironment("Production"));

        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        await handler.TryHandleAsync(context, fve, CancellationToken.None);

        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        context.Response.Body.Position = 0;
        var problem = await JsonSerializer.DeserializeAsync<ValidationProblemDetails>(
            context.Response.Body,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        Assert.NotNull(problem);
        Assert.True(problem.Errors.ContainsKey("Email"));
    }
}
