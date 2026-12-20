using System.Diagnostics;
using CoreDemoProject.Helpers;

namespace CoreDemoProject.Middlewares;

/// <summary>
/// Ensures every HTTP request has an X-Correlation-ID, attaches it to log scopes,
/// and emits structured start/completion logs.
/// </summary>
/// 
public sealed class CorrelationIdMiddleware
{
    public const string HeaderName = "X-Correlation-ID";
    private readonly RequestDelegate _next;
    private readonly ILogger<CorrelationIdMiddleware> _logger;

    public CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, ICorrelationContext correlationContext)
    {
        string correlationId = context.Request.Headers.TryGetValue(HeaderName, out var headerValue) ? headerValue.ToString() : Guid.NewGuid().ToString("N");

        correlationContext.CorrelationId = correlationId;

        // Echo correlation ID back to the client on every response (including errors).
        context.Response.Headers[HeaderName] = correlationId;

        using (_logger.BeginScope(new Dictionary<string,object>
        {
            ["CorrelationId"] = correlationId
        }))
        {
            long startTicks = Stopwatch.GetTimestamp();
            LogMessages.LogRequestStarted(_logger, context.Request.Method, context.Request.Path);

            try
            {
                await _next(context);
            }
            finally
            {
                long elapsedMs = (long)Stopwatch.GetElapsedTime(startTicks).TotalMilliseconds;
                LogMessages.LogRequestCompleted(
                    _logger,
                    context.Request.Method,
                    context.Request.Path,
                    context.Response.StatusCode,
                    elapsedMs);
            }
        }

    }
}