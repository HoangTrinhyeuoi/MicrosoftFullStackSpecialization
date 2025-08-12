using System.Security.Claims;
using Microsoft.Extensions.Options;
using UserManagementAPI.Options;

namespace UserManagementAPI.Middleware;

public class SimpleTokenAuthenticationMiddleware(
    RequestDelegate next,
    ILogger<SimpleTokenAuthenticationMiddleware> logger,
    IOptions<TokenAuthOptions> options)
{
    private static readonly PathString[] AllowAnonymousPrefixes =
    [
        new PathString("/swagger"),
        new PathString("/health"),
        new PathString("/api/diag") // diagnostics endpoint used for testing errors
    ];

    private readonly HashSet<string> _allowedTokens =
        new(options.Value.AllowedTokens ?? [], StringComparer.Ordinal);

    public async Task Invoke(HttpContext context)
    {
        if (ShouldBypassAuth(context.Request.Path))
        {
            await next(context);
            return;
        }

        // Expect: Authorization: Bearer <token>
        if (!context.Request.Headers.TryGetValue("Authorization", out var authHeader) ||
            authHeader.Count == 0 ||
            !authHeader.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            await WriteUnauthorized(context, "Missing or malformed Authorization header.");
            return;
        }

        var token = authHeader.ToString().Substring("Bearer ".Length).Trim();
        if (string.IsNullOrWhiteSpace(token) || !_allowedTokens.Contains(token))
        {
            await WriteUnauthorized(context, "Invalid or unauthorized token.");
            return;
        }

        // Attach a simple ClaimsPrincipal for downstream usage if needed
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, token),
            new Claim(ClaimTypes.Name, "ApiUser")
        };
        var identity = new ClaimsIdentity(claims, "Token");
        context.User = new ClaimsPrincipal(identity);

        await next(context);
    }

    private static bool ShouldBypassAuth(PathString path)
        => AllowAnonymousPrefixes.Any(prefix => path.StartsWithSegments(prefix, StringComparison.OrdinalIgnoreCase));

    private static async Task WriteUnauthorized(HttpContext context, string message)
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new { error = "Unauthorized", detail = message });
    }
}