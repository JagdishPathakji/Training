using Microsoft.Extensions.ObjectPool;

namespace CoreDemoProject.Helpers;

/// <summary>
/// Compile-time source-generated structured log definitions.
/// </summary>
public static partial class LogMessages
{
    [LoggerMessage(
        EventId = 1001,
        Level = LogLevel.Information,
        Message = "HTTP {Method} {Path} started"
    )]
    public static partial void LogRequestStarted(ILogger logger, string method, string path);

    [LoggerMessage(
        EventId = 1002,
        Level = LogLevel.Information,
        Message = "HTTP {Method} {Path} finished with {StatusCode} in {ElapsedMs} ms"
    )]
    public static partial void LogRequestCompleted(ILogger logger, string method, string Path, int statusCode, long elapsedMs);

    [LoggerMessage(
        EventId = 5001,
        Level = LogLevel.Error,
        Message = "Unhandled exception on {Method} {Path}"
    )]
    public static partial void LogUnhandledException(ILogger logger, Exception exception, string method, string path);
}