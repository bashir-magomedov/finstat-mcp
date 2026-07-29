using Microsoft.AspNetCore.Mvc.Testing;
using ModelContextProtocol.Client;

namespace FinStat.Mcp.Tests.Integration;

[Collection("postgres")]
public sealed class McpToolsTests(PostgresFixture postgres) : IAsyncLifetime
{
    private WebApplicationFactory<Program> _factory = null!;
    private McpClient _client = null!;

    public async Task InitializeAsync()
    {
        _factory = McpTestHost.CreateFactory(postgres.ConnectionString);
        _client = await McpTestHost.CreateMcpClientAsync(_factory);
    }

    public async Task DisposeAsync()
    {
        await _client.DisposeAsync();
        await _factory.DisposeAsync();
    }

    [Fact]
    public async Task ListTools_ExposesExactlyTheFourAgreedTools()
    {
        var tools = await _client.ListToolsAsync();

        Assert.Equal(
            ["get_company", "get_financial_statement", "list_companies", "list_metric_definitions"],
            tools.Select(t => t.Name).OrderBy(n => n).ToArray());
    }

    [Fact]
    public async Task ListCompanies_ReturnsAllFiveSeededCompanies()
    {
        var result = McpTestHost.ResultJson(await _client.CallToolAsync("list_companies"));

        Assert.Equal(5, result.GetProperty("total").GetInt32());
        Assert.Equal(5, result.GetProperty("companies").GetArrayLength());
    }

    [Fact]
    public async Task ListCompanies_SearchFindsUnicodeCompanyByEnglishName()
    {
        var result = McpTestHost.ResultJson(await _client.CallToolAsync(
            "list_companies", new Dictionary<string, object?> { ["search"] = "starlight" }));

        Assert.Equal(1, result.GetProperty("total").GetInt32());
        var company = result.GetProperty("companies")[0];
        Assert.Equal("CHN", company.GetProperty("country").GetString());
        Assert.Equal("北京星辰科技有限公司", company.GetProperty("name").GetString());
    }

    [Fact]
    public async Task ListCompanies_CountryFilterWorks()
    {
        var result = McpTestHost.ResultJson(await _client.CallToolAsync(
            "list_companies", new Dictionary<string, object?> { ["country"] = "usa" }));

        Assert.Equal(1, result.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task ListCompanies_PagingLimitsResults()
    {
        var result = McpTestHost.ResultJson(await _client.CallToolAsync(
            "list_companies", new Dictionary<string, object?> { ["page"] = 2, ["pageSize"] = 2 }));

        Assert.Equal(5, result.GetProperty("total").GetInt32());
        Assert.Equal(2, result.GetProperty("companies").GetArrayLength());
    }

    [Fact]
    public async Task GetCompany_ByRegistrationNumber_ReturnsProfileWithYears()
    {
        var result = McpTestHost.ResultJson(await _client.CallToolAsync(
            "get_company", new Dictionary<string, object?> { ["company"] = "US-DE-8837221" }));

        var match = result.GetProperty("match");
        Assert.Equal("Acme Manufacturing Inc", match.GetProperty("company").GetProperty("name").GetString());
        Assert.Equal(
            [2022, 2023, 2024],
            match.GetProperty("statementYears").EnumerateArray().Select(y => y.GetInt32()).ToArray());
    }

    [Fact]
    public async Task GetCompany_AmbiguousFragment_ReturnsCandidates()
    {
        var result = McpTestHost.ResultJson(await _client.CallToolAsync(
            "get_company", new Dictionary<string, object?> { ["company"] = "an" }));

        Assert.False(result.TryGetProperty("match", out _));
        Assert.True(result.GetProperty("candidates").GetArrayLength() >= 2);
    }

    [Fact]
    public async Task GetCompany_UnknownId_ThrowsMcpException()
    {
        var result = await _client.CallToolAsync(
            "get_company", new Dictionary<string, object?> { ["company"] = "9999" });

        Assert.True(result.IsError);
        Assert.Contains("No company with id 9999", McpTestHost.ErrorText(result));
    }

    [Fact]
    public async Task GetFinancialStatement_ReturnsGroupedSectionsWithKnownValues()
    {
        var acme = McpTestHost.ResultJson(await _client.CallToolAsync(
            "get_company", new Dictionary<string, object?> { ["company"] = "US-DE-8837221" }));
        int acmeId = acme.GetProperty("match").GetProperty("company").GetProperty("id").GetInt32();

        var result = McpTestHost.ResultJson(await _client.CallToolAsync(
            "get_financial_statement", new Dictionary<string, object?> { ["companyId"] = acmeId, ["year"] = 2022 }));

        Assert.Equal("USD thousands", result.GetProperty("units").GetString());
        Assert.Equal(909500m, result.GetProperty("incomeStatement").GetProperty("revenue").GetDecimal());
        Assert.Equal(740997m, result.GetProperty("balanceSheet").GetProperty("total_assets").GetDecimal());
        Assert.Equal(-63665m, result.GetProperty("cashFlow").GetProperty("cash_from_investing").GetDecimal());
        Assert.Equal(10, result.GetProperty("incomeStatement").EnumerateObject().Count());
        Assert.Equal(17, result.GetProperty("balanceSheet").EnumerateObject().Count());
        Assert.Equal(6, result.GetProperty("cashFlow").EnumerateObject().Count());
    }

    [Fact]
    public async Task GetFinancialStatement_MissingYear_ReportsAvailableYears()
    {
        var result = await _client.CallToolAsync(
            "get_financial_statement", new Dictionary<string, object?> { ["companyId"] = 1, ["year"] = 1999 });

        Assert.True(result.IsError);
        Assert.Contains("Available years: 2022, 2023, 2024", McpTestHost.ErrorText(result));
    }

    [Fact]
    public async Task ListMetricDefinitions_ReturnsAll33Metrics()
    {
        var result = McpTestHost.ResultJson(await _client.CallToolAsync("list_metric_definitions"));

        Assert.Equal("USD thousands", result.GetProperty("units").GetString());
        var metrics = result.GetProperty("metrics");
        Assert.Equal(33, metrics.GetArrayLength());
        var first = metrics[0];
        Assert.Equal("revenue", first.GetProperty("metricCode").GetString());
        Assert.Equal("addition", first.GetProperty("direction").GetString());
    }
}
