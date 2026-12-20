using System.Net;
using CoreDemoProject.Helpers;

namespace CoreDemoProject.Middlewares;

/// <summary>
/// Catches unhandled exceptions from downstream middleware/endpoints
/// and returns a standard Response&lt;T&gt; JSON error.
/// </summary>

public sealed class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    //Built-in .NET service that tells you whether ASPNETCORE_ENVIRONMENT is Development, Staging, or Production.
    private readonly IHostEnvironment _environment;

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger,
        IHostEnvironment environment
    )
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context, ICorrelationContext correlationContext)
    {
        try
        {
            await _next(context);
        }
        catch(Exception ex)
        {
            LogMessages.LogUnhandledException(
                _logger, ex, context.Request.Method, context.Request.Path);

            // HasStarted == false (99.9% of API requests) - Crashed before any bytes were sent to the client. Runs Clear(), sets 500, and sends your clean Response<object> JSON
            // HasStarted == true (rare mid-stream crash)	200 OK + first chunk already left the server. Hits if (HasStarted) throw; → Kestrel aborts the TCP connection so the client gets a network error instead of trusting a half-finished 200 OK

            if (context.Response.HasStarted)
                throw;

            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;

            if (!string.IsNullOrWhiteSpace(correlationContext.CorrelationId))
                context.Response.Headers[CorrelationIdMiddleware.HeaderName] = correlationContext.CorrelationId;

            string message = _environment.IsDevelopment()
                ? $"Unhandled error: {ex.Message} (CorrelationId: {correlationContext.CorrelationId})"
                : $"An unexpected server error occurred. Reference ID: {correlationContext.CorrelationId}";

            Response<object> objError = Response<object>.Error(
                message, HttpStatusCode.InternalServerError);

            await context.Response.WriteAsJsonAsync(objError);

        }
    }
}