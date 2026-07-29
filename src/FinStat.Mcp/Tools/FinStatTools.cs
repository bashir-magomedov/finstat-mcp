using System.ComponentModel;
using FinStat.Mcp.Data;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace FinStat.Mcp.Tools;

[McpServerToolType]
public sealed class FinStatTools(FinStatRepository repository)
{
    [McpServerTool(Name = "list_companies", ReadOnly = true, Idempotent = true)]
    [Description("Lists companies available in the database, paginated. Returns compact rows (id, names, registration number, country, sector) plus the total match count. Use get_company for a full profile.")]
    public async Task<ListCompaniesResponse> ListCompanies(
        [Description("Optional case-insensitive fragment matched against the native or English company name, or an exact registration number.")]
        string? search = null,
        [Description("Optional ISO3 country code filter, e.g. 'USA'.")]
        string? country = null,
        [Description("Optional sector filter, exact match, case-insensitive, e.g. 'Industrials'.")]
        string? sector = null,
        [Description("1-based page number. Default 1.")]
        int? page = null,
        [Description("Page size, 1-200. Default 50.")]
        int? pageSize = null,
        CancellationToken cancellationToken = default)
    {
        (int normalizedPage, int normalizedPageSize) = Paging.Normalize(page, pageSize);
        (int total, IReadOnlyList<CompanySummary> items) = await repository.ListCompaniesAsync(
            search, country, sector, normalizedPage, normalizedPageSize, cancellationToken);
        return new ListCompaniesResponse(total, normalizedPage, normalizedPageSize, items);
    }

    [McpServerTool(Name = "get_company", ReadOnly = true, Idempotent = true)]
    [Description("Returns the full profile of one company plus the fiscal years for which financial statements exist. Accepts a numeric company id, an exact registration number, or a case-insensitive name fragment. If several companies match, returns the candidates instead — pick one and call again with its id.")]
    public async Task<GetCompanyResponse> GetCompany(
        [Description("Company id (number), exact registration number, or name fragment.")]
        string company,
        CancellationToken cancellationToken = default)
    {
        if (int.TryParse(company, out int id))
        {
            CompanyDetail? byId = await repository.GetCompanyByIdAsync(id, cancellationToken)
                ?? throw new McpException($"No company with id {id}. Use list_companies to discover valid ids.");
            return new GetCompanyResponse(await ToProfile(byId, cancellationToken), null);
        }

        IReadOnlyList<CompanySummary> matches = await repository.FindCompaniesAsync(company, cancellationToken);
        return matches.Count switch
        {
            0 => throw new McpException($"No company matches '{company}'. Try list_companies with a broader search."),
            1 => new GetCompanyResponse(
                await ToProfile((await repository.GetCompanyByIdAsync(matches[0].Id, cancellationToken))!, cancellationToken),
                null),
            _ => new GetCompanyResponse(null, matches)
        };
    }

    [McpServerTool(Name = "get_financial_statement", ReadOnly = true, Idempotent = true)]
    [Description($"Returns the unified financial statement of a company for one fiscal year, grouped into income statement, balance sheet and cash flow. All values are in {StatementResponseBuilder.Units}. Expense metrics are stored positive; see list_metric_definitions for each metric's meaning and sign convention.")]
    public async Task<FinancialStatementResponse> GetFinancialStatement(
        [Description("Numeric company id, as returned by list_companies or get_company.")]
        int companyId,
        [Description("Fiscal year, e.g. 2024.")]
        int year,
        CancellationToken cancellationToken = default)
    {
        CompanyDetail company = await repository.GetCompanyByIdAsync(companyId, cancellationToken)
            ?? throw new McpException($"No company with id {companyId}. Use list_companies to discover valid ids.");

        IReadOnlyList<MetricValueRow> rows = await repository.GetStatementValuesAsync(companyId, year, cancellationToken);
        if (rows.Count == 0)
        {
            IReadOnlyList<int> years = await repository.GetStatementYearsAsync(companyId, cancellationToken);
            throw new McpException(
                $"No financial statement for '{company.Name}' in {year}. Available years: {string.Join(", ", years)}.");
        }

        return StatementResponseBuilder.Build(companyId, company.EngName ?? company.Name, year, rows);
    }

    [McpServerTool(Name = "list_metric_definitions", ReadOnly = true, Idempotent = true)]
    [Description($"Returns the catalog of all metrics used in financial statements: code, statement (IS/BS/CF), display name, meaning, and sign convention ('deduction' metrics are stored positive and subtracted in derivations; 'signed' metrics carry their natural sign). All values are in {StatementResponseBuilder.Units}.")]
    public async Task<ListMetricDefinitionsResponse> ListMetricDefinitions(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<MetricDefinitionRow> metrics = await repository.GetMetricDefinitionsAsync(cancellationToken);
        return new ListMetricDefinitionsResponse(StatementResponseBuilder.Units, metrics);
    }

    private async Task<CompanyProfile> ToProfile(CompanyDetail detail, CancellationToken cancellationToken)
    {
        IReadOnlyList<int> years = await repository.GetStatementYearsAsync(detail.Id, cancellationToken);
        return new CompanyProfile(detail, years);
    }
}

public sealed record ListCompaniesResponse(int Total, int Page, int PageSize, IReadOnlyList<CompanySummary> Companies);

public sealed record CompanyProfile(CompanyDetail Company, IReadOnlyList<int> StatementYears);

public sealed record GetCompanyResponse(CompanyProfile? Match, IReadOnlyList<CompanySummary>? Candidates);

public sealed record ListMetricDefinitionsResponse(string Units, IReadOnlyList<MetricDefinitionRow> Metrics);
