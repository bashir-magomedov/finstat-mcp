namespace FinStat.Mcp.Auth;

public enum AuthMode
{
    None,
    ApiKey
}

public sealed record AuthSettings(AuthMode Mode, string? ApiKey)
{
    /// <summary>
    /// Auth configuration is an explicit per-environment choice: either an API key or a
    /// deliberate opt-out. Anything else refuses to start (ADR-0005).
    /// </summary>
    public static AuthSettings Resolve(string? mode, string? apiKey) =>
        mode?.Trim().ToLowerInvariant() switch
        {
            "apikey" when !string.IsNullOrWhiteSpace(apiKey) => new AuthSettings(AuthMode.ApiKey, apiKey),
            "apikey" => throw new InvalidOperationException(
                "Auth:Mode is 'ApiKey' but Auth:ApiKey is empty. Provide a key or set Auth:Mode to 'None'."),
            "none" when string.IsNullOrEmpty(apiKey) => new AuthSettings(AuthMode.None, null),
            "none" => throw new InvalidOperationException(
                "Auth:Mode is 'None' but Auth:ApiKey is set. Remove the key or set Auth:Mode to 'ApiKey'."),
            null or "" => throw new InvalidOperationException(
                "Auth:Mode is not configured. Set Auth:Mode to 'ApiKey' (with Auth:ApiKey) or explicitly to 'None'. " +
                "The server refuses to guess whether this environment should be authenticated."),
            var other => throw new InvalidOperationException(
                $"Auth:Mode '{other}' is not recognized. Use 'ApiKey' or 'None'.")
        };
}
