using CustomBuilds.Application.Exceptions;
using CustomBuilds.Domain.Entities;
using CustomBuilds.Domain.Exceptions;
using FluentValidation;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CustomBuilds.Api.Middlewares;

public sealed class GlobalExceptionMiddleware(
    RequestDelegate next,
    ILogger<GlobalExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            if (!context.Response.HasStarted)
            {
                context.Response.Clear();
                context.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;
            }
        }
        catch (Exception error) when (!context.Response.HasStarted)
        {
            context.Response.Clear();
            await CreateResult(context, error).ExecuteAsync(context);
        }
    }

    private IResult CreateResult(
        HttpContext context,
        Exception error)
    {
        if (error is ValidationException validation)
        {
            var errors = validation.Errors.GroupBy(failure => failure.PropertyName)
                .ToDictionary(group => group.Key, group => group.Select(failure => failure.ErrorMessage).ToArray());
            var problem = new HttpValidationProblemDetails(errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "One or more validation errors occurred.",
                Detail = validation.Errors.FirstOrDefault()?.ErrorMessage
            };
            problem.Extensions["traceId"] = context.TraceIdentifier;
            return Results.Json(problem, contentType: "application/problem+json", statusCode: problem.Status);
        }

        var (status, detail) = error switch
        {
            BusinessRuleException => (StatusCodes.Status400BadRequest, error.Message),
            BadHttpRequestException badRequest => (badRequest.StatusCode, "The HTTP request could not be processed."),
            NotFoundException or DomainNotFoundException => (StatusCodes.Status404NotFound, error.Message),
            ConflictException or DomainConflictException => (StatusCodes.Status409Conflict, error.Message),
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "The record changed. Reload and try again."),
            DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 } } duplicate
                when duplicate.Entries.Any(entry => entry.Entity is Cart) =>
                (StatusCodes.Status409Conflict, "The cart changed. Please try again."),
            TimeoutException => (StatusCodes.Status503ServiceUnavailable, "The service timed out. Please try again."),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred.")
        };

        if (status >= StatusCodes.Status500InternalServerError)
            logger.LogError(error, "Request failed with {StatusCode}. Trace ID: {TraceId}", status, context.TraceIdentifier);

        var extensions = new Dictionary<string, object?> { ["traceId"] = context.TraceIdentifier };
        if (error is ConflictException { Code: { } code })
            extensions["code"] = code;

        return Results.Problem(statusCode: status, detail: detail, extensions: extensions);
    }
}
