using System.Net.Mime;
using System.Text.Json;

namespace UserManagementAPI.Middleware;

public class SimpleErrorHandlingMiddleware(RequestDelegate next, ILogger<SimpleErrorHandlingMiddleware> logger)
{
    public async Task Invoke(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            context.Response.StatusCode = 499; // Client Closed Request (non-standard but widely used)
        }
        catch (Exception ex)
        {
            var traceId = context.TraceIdentifier;
            logger.LogError(ex, "Unhandled exception. TraceId={TraceId}, Path={Path}", traceId, context.Request.Path);

            var env = context.RequestServices.GetRequiredService<IHostEnvironment>();
            var payload = new
            {
                error = "Internal server error.",
                traceId,
                // Include detail in Development to aid debugging
                detail = env.IsDevelopment() ? ex.Message : null
            };

            context.Response.Clear();
            context.Response.ContentType = MediaTypeNames.Application.Json;
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsync(JsonSerializer.Serialize(payload));
        }
    }
}