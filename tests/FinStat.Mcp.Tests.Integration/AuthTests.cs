using System.Net;
using System.Net.Http.Json;

namespace FinStat.Mcp.Tests.Integration;

[Collection("postgres")]
public sealed class AuthTests(PostgresFixture postgres)
{
    private const string ApiKey = "test-key-123";

    [Fact]
    public async Task ApiKeyMode_RejectsRequestsWithoutKey()
    {
        await using var factory = McpTestHost.CreateFactory(postgres.ConnectionString, authMode: "ApiKey", apiKey: ApiKey);
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/mcp", new { });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ApiKeyMode_RejectsWrongKey()
    {
        await using var factory = McpTestHost.CreateFactory(postgres.ConnectionString, authMode: "ApiKey", apiKey: ApiKey);
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", "wrong-key");

        var response = await client.PostAsJsonAsync("/mcp", new { });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ApiKeyMode_AcceptsCorrectBearerKey()
    {
        await using var factory = McpTestHost.CreateFactory(postgres.ConnectionString, authMode: "ApiKey", apiKey: ApiKey);
        await using var mcpClient = await McpTestHost.CreateMcpClientAsync(factory, bearerToken: ApiKey);

        var tools = await mcpClient.ListToolsAsync();

        Assert.Equal(4, tools.Count);
    }

    [Fact]
    public void UnconfiguredAuth_RefusesToStart()
    {
        using var factory = McpTestHost.CreateFactory(postgres.ConnectionString, authMode: "");

        var ex = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

        Assert.Contains("Auth:Mode is not configured", ex.ToString());
    }
}
