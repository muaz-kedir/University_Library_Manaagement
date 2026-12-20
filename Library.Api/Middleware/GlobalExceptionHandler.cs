using FluentValidation;
using Library.Application.Exceptions;
using Library.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Library.Api.Middleware;

/// <summary>
/// Centralized exception handler returning RFC 7807 ProblemDetails / ValidationProblemDetails.
/// Never leaks stack traces, connection strings, secrets, or SQL text in production.
/// </summary>
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;
    private readonly IHostEnvironment _environment;

    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger,
        IHostEnvironment environment)
    {
        _logger = logger;
        _environment = environment;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var correlationId = httpContext.Items.TryGetValue(CorrelationIdMiddleware.HeaderName, out var cid)
            ? cid?.ToString()
            : httpContext.TraceIdentifier;

        ProblemDetails problem = exception switch
        {
            RequestValidationException rve => CreateValidationProblem(
                httpContext, StatusCodes.Status400BadRequest, "Validation Failed", rve.Message, rve.Errors),

            ValidationException fve => CreateValidationProblem(
                httpContext,
                StatusCodes.Status400BadRequest,
                "Validation Failed",
                "One or more validation errors occurred.",
                fve.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray())),

            UnauthorizedAppException uae => CreateProblem(
                httpContext, StatusCodes.Status401Unauthorized, "Unauthorized", uae.Message),

            UnauthorizedAccessException => CreateProblem(
                httpContext, StatusCodes.Status401Unauthorized, "Unauthorized", "Authentication is required."),

            ForbiddenException fe => CreateProblem(
                httpContext, StatusCodes.Status403Forbidden, "Forbidden", fe.Message),

            NotFoundException nfe => CreateProblem(
                httpContext, StatusCodes.Status404NotFound, "Not Found", nfe.Message),

            ConflictException ce => CreateProblem(
                httpContext, StatusCodes.Status409Conflict, "Conflict", ce.Message),

            DomainException de => CreateProblem(
                httpContext, StatusCodes.Status409Conflict, "Domain Rule Violation", de.Message),

            DbUpdateException dbEx => MapDatabaseException(httpContext, dbEx),

            _ => CreateProblem(
                httpContext,
                StatusCodes.Status500InternalServerError,
                "Internal Server Error",
                "An unexpected error occurred. Please try again later.")
        };

        problem.Extensions["traceId"] = httpContext.TraceIdentifier;
        if (!string.IsNullOrWhiteSpace(correlationId))
        {
            problem.Extensions["correlationId"] = correlationId;
        }

        if (_environment.IsDevelopment() && problem.Status == StatusCodes.Status500InternalServerError)
        {
            problem.Extensions["exceptionType"] = exception.GetType().Name;
        }

        if (problem.Status >= StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(
                exception,
                "Unhandled exception for {Method} {Path}. CorrelationId: {CorrelationId}",
                httpContext.Request.Method,
                httpContext.Request.Path,
                correlationId);
        }
        else
        {
            _logger.LogWarning(
                "Request failed with {StatusCode} ({Title}) for {Method} {Path}. CorrelationId: {CorrelationId}",
                problem.Status,
                problem.Title,
                httpContext.Request.Method,
                httpContext.Request.Path,
                correlationId);
        }

        httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        await httpContext.Response.WriteAsJsonAsync(
            problem,
            problem.GetType(),
            options: null,
            contentType: "application/problem+json",
            cancellationToken: cancellationToken);
        return true;
    }

    private static ProblemDetails MapDatabaseException(HttpContext httpContext, DbUpdateException exception)
    {
        if (exception.InnerException is PostgresException pg)
        {
            return pg.SqlState switch
            {
                PostgresErrorCodes.UniqueViolation => CreateProblem(
                    httpContext,
                    StatusCodes.Status409Conflict,
                    "Conflict",
                    "A record with conflicting unique values already exists."),

                PostgresErrorCodes.ForeignKeyViolation => CreateProblem(
                    httpContext,
                    StatusCodes.Status409Conflict,
                    "Conflict",
                    "The operation conflicts with existing related records."),

                PostgresErrorCodes.CheckViolation => CreateProblem(
                    httpContext,
                    StatusCodes.Status400BadRequest,
                    "Constraint Violation",
                    "One or more values violate database integrity rules."),

                PostgresErrorCodes.NotNullViolation => CreateProblem(
                    httpContext,
                    StatusCodes.Status400BadRequest,
                    "Required Field Missing",
                    "One or more required fields were not provided."),

                _ => CreateProblem(
                    httpContext,
                    StatusCodes.Status500InternalServerError,
                    "Database Error",
                    "A database error occurred while processing the request.")
            };
        }

        return CreateProblem(
            httpContext,
            StatusCodes.Status500InternalServerError,
            "Database Error",
            "A database error occurred while processing the request.");
    }

    private static ProblemDetails CreateProblem(HttpContext context, int status, string title, string detail)
    {
        return new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Type = $"https://httpstatuses.com/{status}",
            Instance = context.Request.Path
        };
    }

    private static ValidationProblemDetails CreateValidationProblem(
        HttpContext context,
        int status,
        string title,
        string detail,
        IDictionary<string, string[]> errors)
    {
        return new ValidationProblemDetails(errors)
        {
            Status = status,
            Title = title,
            Detail = detail,
            Type = $"https://httpstatuses.com/{status}",
            Instance = context.Request.Path
        };
    }
}
