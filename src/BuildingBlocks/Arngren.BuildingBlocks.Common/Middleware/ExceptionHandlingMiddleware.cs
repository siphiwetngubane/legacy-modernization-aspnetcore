using System.Data.Common;
using Arngren.BuildingBlocks.Common.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Arngren.BuildingBlocks.Common.Middleware;

/// <summary>
/// Translates domain exceptions into RFC-7807 problem responses so that every
/// service in the platform fails in exactly the same, predictable way.
///
/// In Development the actual exception is included in the response. Hiding it is
/// right in production and actively unhelpful on a developer's machine, where an
/// opaque 500 costs far more than it protects.
/// </summary>
public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            var (status, title, detail) = Describe(ex);

            if (status >= StatusCodes.Status500InternalServerError)
                _logger.LogError(ex, "Unhandled exception on {Method} {Path}",
                    context.Request.Method, context.Request.Path);
            else
                _logger.LogWarning("Handled {Type} on {Path}: {Message}",
                    ex.GetType().Name, context.Request.Path, ex.Message);

            if (context.Response.HasStarted)
                throw;

            context.Response.Clear();
            context.Response.StatusCode = status;
            context.Response.ContentType = "application/problem+json";

            var problem = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = detail,
                Instance = context.Request.Path
            };
            problem.Extensions["correlationId"] = context.TraceIdentifier;

            if (_environment.IsDevelopment())
            {
                problem.Extensions["exception"] = ex.GetType().FullName;
                problem.Extensions["exceptionMessage"] = ex.Message;
                problem.Extensions["innerException"] = ex.InnerException?.Message;
                problem.Extensions["stackTrace"] = ex.StackTrace?
                    .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
                    .Take(12)
                    .Select(line => line.Trim())
                    .ToArray();
            }

            await context.Response.WriteAsJsonAsync(problem);
        }
    }

    private static (int Status, string Title, string Detail) Describe(Exception ex) => ex switch
    {
        NotFoundException => (StatusCodes.Status404NotFound, "Resource not found", ex.Message),

        ConflictException => (StatusCodes.Status409Conflict, "Conflict", ex.Message),

        DomainException => (StatusCodes.Status400BadRequest, "Invalid request", ex.Message),

        UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Unauthorised", ex.Message),

        // A database that cannot be reached is an infrastructure problem, not a
        // bad request. Saying so plainly saves a lot of guessing.
        DbException => (
            StatusCodes.Status503ServiceUnavailable,
            "Database unavailable",
            "The service could not reach its database. Check that SQL Server LocalDB is running " +
            "(sqllocaldb info), or point the connection string at another SQL Server instance."),

        InvalidOperationException when IsModelBuildingFailure(ex) => (
            StatusCodes.Status500InternalServerError,
            "Data model error",
            $"Entity Framework could not build the model: {ex.Message}"),

        _ => (
            StatusCodes.Status500InternalServerError,
            "Unexpected error",
            "An unexpected error occurred. The incident has been logged.")
    };

    private static bool IsModelBuildingFailure(Exception ex) =>
        ex.Message.Contains("backing field", StringComparison.OrdinalIgnoreCase)
        || ex.Message.Contains("no suitable constructor", StringComparison.OrdinalIgnoreCase)
        || ex.Message.Contains("cannot be mapped", StringComparison.OrdinalIgnoreCase);
}
