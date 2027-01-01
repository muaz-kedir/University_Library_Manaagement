using FluentValidation;
using Library.Api.Middleware;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Library.Api.Filters;

/// <summary>
/// Automatically resolves and runs FluentValidation validators registered in DI
/// for controller action arguments, returning RFC 7807 ValidationProblemDetails (HTTP 400)
/// without throwing an exception through ExceptionHandlerMiddleware.
/// </summary>
public sealed class FluentValidationFilter : IAsyncActionFilter
{
    private readonly ILogger<FluentValidationFilter> _logger;

    public FluentValidationFilter(ILogger<FluentValidationFilter> logger)
    {
        _logger = logger;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument is null)
            {
                continue;
            }

            var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
            if (context.HttpContext.RequestServices.GetService(validatorType) is not IValidator validator)
            {
                continue;
            }

            var validationContext = new ValidationContext<object>(argument);
            var result = await validator.ValidateAsync(validationContext, context.HttpContext.RequestAborted);
            if (!result.IsValid)
            {
                var errors = result.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

                var httpContext = context.HttpContext;
                var correlationId = httpContext.Items.TryGetValue(CorrelationIdMiddleware.HeaderName, out var cid)
                    ? cid?.ToString()
                    : httpContext.TraceIdentifier;

                var problem = new ValidationProblemDetails(errors)
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Validation Failed",
                    Detail = "One or more validation errors occurred.",
                    Type = "https://httpstatuses.com/400",
                    Instance = httpContext.Request.Path
                };
                problem.Extensions["traceId"] = httpContext.TraceIdentifier;
                if (!string.IsNullOrWhiteSpace(correlationId))
                {
                    problem.Extensions["correlationId"] = correlationId;
                }

                _logger.LogWarning(
                    "Request failed with {StatusCode} (Validation Failed) for {Method} {Path}. InvalidFields: {InvalidFields}. CorrelationId: {CorrelationId}",
                    StatusCodes.Status400BadRequest,
                    httpContext.Request.Method,
                    httpContext.Request.Path,
                    string.Join(", ", errors.Keys),
                    correlationId);

                context.Result = new BadRequestObjectResult(problem)
                {
                    ContentTypes = { "application/problem+json" }
                };
                return;
            }
        }

        await next();
    }
}
