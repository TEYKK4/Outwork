using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Outwork.API.Domain.Exceptions;
using Outwork.API.Middleware;

namespace Outwork.UnitTests;

public class ExceptionHandlingMiddlewareTests
{
    private static async Task<(int status, string? error)> InvokeThrowing(Exception exception, HttpContext? context = null)
    {
        context ??= new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        var middleware = new ExceptionHandlingMiddleware(_ => throw exception,
            NullLogger<ExceptionHandlingMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        context.Response.Body.Position = 0;
        var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
        var error = body.Length == 0 ? null : JsonDocument.Parse(body).RootElement.GetProperty("error").GetString();
        return (context.Response.StatusCode, error);
    }

    [Fact]
    public async Task InvokeAsync_DomainException_Returns400WithMessage()
    {
        var (status, error) = await InvokeThrowing(new DomainException("Profile not found."));

        status.Should().Be(400);
        error.Should().Be("Profile not found.");
    }

    [Fact]
    public async Task InvokeAsync_RateLimitExceededException_Returns429WithMessage()
    {
        var (status, error) = await InvokeThrowing(new RateLimitExceededException("Too many generation attempts today."));

        status.Should().Be(429);
        error.Should().Be("Too many generation attempts today.");
    }

    [Fact]
    public async Task InvokeAsync_AiUnavailableException_Returns503WithMessage()
    {
        var (status, error) = await InvokeThrowing(new AiUnavailableException("AI service timed out."));

        status.Should().Be(503);
        error.Should().Be("AI service timed out.");
    }

    [Fact]
    public async Task InvokeAsync_InvalidAiResponseException_Returns502WithMessage()
    {
        var (status, error) = await InvokeThrowing(new InvalidAiResponseException("AI response is not a usable workout plan."));

        status.Should().Be(502);
        error.Should().Be("AI response is not a usable workout plan.");
    }

    [Fact]
    public async Task InvokeAsync_UnexpectedException_Returns500WithGenericMessage()
    {
        var (status, error) = await InvokeThrowing(new InvalidOperationException("secret detail"));

        status.Should().Be(500);
        error.Should().Be("An unexpected error occurred.");
    }

    [Fact]
    public async Task InvokeAsync_ClientAborted_Returns499WithoutBody()
    {
        using var aborted = new CancellationTokenSource();
        aborted.Cancel();
        var context = new DefaultHttpContext { RequestAborted = aborted.Token };

        var (status, error) = await InvokeThrowing(new OperationCanceledException(aborted.Token), context);

        status.Should().Be(499);
        error.Should().BeNull();
    }

    [Fact]
    public async Task InvokeAsync_CancellationWithoutAbort_Returns500()
    {
        var (status, _) = await InvokeThrowing(new OperationCanceledException());

        status.Should().Be(500);
    }
}
