using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace FinStat.Mcp.Tests.Integration;

public static class McpTestHost
{
    public static WebApplicationFactory<Program> CreateFactory(
        string connectionString, string authMode = "None", string? apiKey = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            // UseSetting (not ConfigureAppConfiguration): these values must be visible to
            // top-level statements in Program.cs that read configuration before Build().
            builder.UseSetting("ConnectionStrings:FinStatDb", connectionString);
            builder.UseSetting("Auth:Mode", authMode);
            if (apiKey is not null)
            {
                builder.UseSetting("Auth:ApiKey", apiKey);
            }
        });

    public static async Task<McpClient> CreateMcpClientAsync(
        WebApplicationFactory<Program> factory, string? bearerToken = null)
    {
        var transport = new HttpClientTransport(
            new HttpClientTransportOptions
            {
                Endpoint = new Uri(factory.Server.BaseAddress, "/mcp"),
                TransportMode = HttpTransportMode.StreamableHttp,
                AdditionalHeaders = bearerToken is null
                    ? null
                    : new Dictionary<string, string> { ["Authorization"] = $"Bearer {bearerToken}" }
            },
            factory.CreateClient());
        return await McpClient.CreateAsync(transport);
    }

    public static JsonElement ResultJson(CallToolResult result) =>
        JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text).RootElement;

    public static string ErrorText(CallToolResult result) =>
        string.Concat(result.Content.OfType<TextContentBlock>().Select(block => block.Text));
}
