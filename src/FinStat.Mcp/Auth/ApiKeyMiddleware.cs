namespace FinStat.Mcp.Auth;

public sealed class ApiKeyMiddleware(RequestDelegate next, AuthSettings settings)
{
    private const string BearerPrefix = "Bearer ";

    public async Task InvokeAsync(HttpContext context)
    {
        if (settings.Mode == AuthMode.ApiKey && !IsAuthorized(context))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { error = "Unauthorized. Send 'Authorization: Bearer <api key>'." });
            return;
        }

        await next(context);
    }

    private bool IsAuthorized(HttpContext context)
    {
        string header = context.Request.Headers.Authorization.ToString();
        return header.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase)
               && ApiKeyValidator.Matches(settings.ApiKey!, header[BearerPrefix.Length..].Trim());
    }
}
