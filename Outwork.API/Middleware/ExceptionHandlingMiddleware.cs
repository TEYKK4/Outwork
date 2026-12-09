using Outwork.API.Domain.Exceptions;

namespace Outwork.API.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try { await _next(context); }
        catch (DomainException ex)
        {
            context.Response.StatusCode = 400;
            await context.Response.WriteAsJsonAsync(new { error = ex.Message });
        }
        catch (RateLimitExceededException ex)
        {
            context.Response.StatusCode = 429;
            await context.Response.WriteAsJsonAsync(new { error = ex.Message });
        }
        catch (AiUnavailableException ex)
        {
            _logger.LogWarning(ex, "AI provider unavailable");
            context.Response.StatusCode = 503;
            await context.Response.WriteAsJsonAsync(new { error = ex.Message });
        }
        catch (InvalidAiResponseException ex)
        {
            _logger.LogWarning(ex, "AI provider returned an unusable response");
            context.Response.StatusCode = 502;
            await context.Response.WriteAsJsonAsync(new { error = ex.Message });
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // the client (or the reverse proxy) closed the connection; nobody is left to answer,
            // but 499 keeps aborted requests apart from successful ones in the logs
            _logger.LogInformation("Request aborted by the client");
            if (!context.Response.HasStarted)
                context.Response.StatusCode = 499;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception");
            context.Response.StatusCode = 500;
            await context.Response.WriteAsJsonAsync(new { error = "An unexpected error occurred." });
        }
    }
}
