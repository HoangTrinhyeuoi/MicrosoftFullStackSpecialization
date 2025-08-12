using System.Diagnostics;

namespace UserManagementAPI.Middleware;

public class RequestResponseLoggingMiddleware(RequestDelegate next, ILogger<RequestResponseLoggingMiddleware> logger)
{
    public async Task Invoke(HttpContext context)
    {
        var sw = Stopwatch.StartNew();
        var method = context.Request.Method;
        var path = context.Request.Path;
        var traceId = context.TraceIdentifier;

        try
        {
            await next(context);
        }
        finally
        {
            sw.Stop();
            var status = context.Response?.StatusCode;
            logger.LogInformation(
                "HTTP {Method} {Path} -> {Status} in {ElapsedMs}ms TraceId={TraceId}",
                method, path, status, sw.ElapsedMilliseconds, traceId);
        }
    }
}