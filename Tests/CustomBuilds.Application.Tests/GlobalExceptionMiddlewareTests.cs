using System.Text.Json;
using CustomBuilds.Api.Middlewares;
using CustomBuilds.Application.Exceptions;
using CustomBuilds.Domain.Exceptions;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CustomBuilds.Application.Tests;

public sealed class GlobalExceptionMiddlewareTests
{
    public static TheoryData<Exception, int, string> ErrorResponses => new()
    {
        { new ValidationException([new ValidationFailure("name", "Enter a name.")]), 400, "Enter a name." },
        { new BusinessRuleException("Invalid selection."), 400, "Invalid selection." },
        { new BadHttpRequestException("Internal header details", 413), 413, "The HTTP request could not be processed." },
        { new NotFoundException("Order not found."), 404, "Order not found." },
        { new DomainNotFoundException("Option not found."), 404, "Option not found." },
        { new ConflictException("Version changed."), 409, "Version changed." },
        { new DomainConflictException("Out of stock."), 409, "Out of stock." },
        { new DbUpdateConcurrencyException("Internal SQL details"), 409, "The record changed. Reload and try again." },
        { new TimeoutException("Internal timeout details"), 503, "The service timed out. Please try again." },
        { new DbUpdateException("Internal SQL error"), 500, "An unexpected error occurred." },
        { new InvalidOperationException("Internal handler details"), 500, "An unexpected error occurred." },
        { new ArgumentException("Internal argument details"), 500, "An unexpected error occurred." }
    };

    [Theory]
    [MemberData(nameof(ErrorResponses))]
    public async Task ReturnsProblemDetailsForDownstreamErrors(
        Exception error,
        int status,
        string detail)
    {
        var registrations = new ServiceCollection().AddLogging().AddProblemDetails();
        registrations.AddControllers();
        await using var services = registrations.BuildServiceProvider();
        var context = new DefaultHttpContext { RequestServices = services, TraceIdentifier = "test-trace" };
        await using var body = new MemoryStream();
        context.Response.Body = body;
        var middleware = new GlobalExceptionMiddleware(_ => throw error, NullLogger<GlobalExceptionMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        body.Position = 0;
        using var json = await JsonDocument.ParseAsync(body);
        Assert.Equal(status, context.Response.StatusCode);
        Assert.Equal(detail, json.RootElement.GetProperty("detail").GetString());
        Assert.Equal("test-trace", json.RootElement.GetProperty("traceId").GetString());
        if (error is ValidationException)
            Assert.Equal("Enter a name.", json.RootElement.GetProperty("errors").GetProperty("name")[0].GetString());
    }

    [Fact]
    public async Task ClientCancellationDoesNotWriteAProblemBody()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        var context = new DefaultHttpContext { RequestAborted = cancellation.Token };
        await using var body = new MemoryStream();
        context.Response.Body = body;
        var middleware = new GlobalExceptionMiddleware(_ => throw new OperationCanceledException(cancellation.Token),
            NullLogger<GlobalExceptionMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status499ClientClosedRequest, context.Response.StatusCode);
        Assert.Equal(0, body.Length);
    }
}
