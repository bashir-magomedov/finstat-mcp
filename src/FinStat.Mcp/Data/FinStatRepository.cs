using Dapper;
using Npgsql;

namespace FinStat.Mcp.Data;

public sealed class FinStatRepository(NpgsqlDataSource dataSource)
{
    private const string CompanySummaryColumns =
        "id, name, eng_name, registration_number, country, sector";

    public async Task<(int Total, IReadOnlyList<CompanySummary> Items)> ListCompaniesAsync(
        string? search, string? country, string? sector, int page, int pageSize, CancellationToken cancellationToken)
    {
        const string where = """
            where (@Search is null
                   or name ilike '%' || @Search || '%'
                   or eng_name ilike '%' || @Search || '%'
                   or registration_number = @Search)
              and (@Country is null or country = upper(@Country))
              and (@Sector is null or sector ilike @Sector)
            """;

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var multi = await connection.QueryMultipleAsync(
            new CommandDefinition(
                $"""
                 select count(*) from companies {where};
                 select {CompanySummaryColumns} from companies {where}
                 order by name
                 offset @Offset limit @Limit;
                 """,
                new { Search = search, Country = country, Sector = sector, Offset = (page - 1) * pageSize, Limit = pageSize },
                cancellationToken: cancellationToken));

        int total = await multi.ReadSingleAsync<int>();
        var items = (await multi.ReadAsync<CompanySummary>()).AsList();
        return (total, items);
    }

    public async Task<CompanyDetail?> GetCompanyByIdAsync(int id, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<CompanyDetail>(
            new CommandDefinition(
                "select * from companies where id = @Id",
                new { Id = id },
                cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<CompanySummary>> FindCompaniesAsync(string query, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var byRegistration = (await connection.QueryAsync<CompanySummary>(
            new CommandDefinition(
                $"select {CompanySummaryColumns} from companies where registration_number = @Query",
                new { Query = query },
                cancellationToken: cancellationToken))).AsList();
        if (byRegistration.Count > 0)
        {
            return byRegistration;
        }

        return (await connection.QueryAsync<CompanySummary>(
            new CommandDefinition(
                $"""
                 select {CompanySummaryColumns} from companies
                 where name ilike '%' || @Query || '%' or eng_name ilike '%' || @Query || '%'
                 order by name
                 """,
                new { Query = query },
                cancellationToken: cancellationToken))).AsList();
    }

    public async Task<IReadOnlyList<int>> GetStatementYearsAsync(int companyId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        return (await connection.QueryAsync<int>(
            new CommandDefinition(
                "select distinct year from financial_statement_values where company_id = @CompanyId order by year",
                new { CompanyId = companyId },
                cancellationToken: cancellationToken))).AsList();
    }

    public async Task<IReadOnlyList<MetricValueRow>> GetStatementValuesAsync(
        int companyId, int year, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        return (await connection.QueryAsync<MetricValueRow>(
            new CommandDefinition(
                """
                select v.metric_code, d.statement, d.display_order, v.value
                from financial_statement_values v
                join metric_definitions d on d.metric_code = v.metric_code
                where v.company_id = @CompanyId and v.year = @Year
                order by d.display_order
                """,
                new { CompanyId = companyId, Year = year },
                cancellationToken: cancellationToken))).AsList();
    }

    public async Task<IReadOnlyList<MetricDefinitionRow>> GetMetricDefinitionsAsync(CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        return (await connection.QueryAsync<MetricDefinitionRow>(
            new CommandDefinition(
                """
                select metric_code, statement, display_order, display_name, meaning, direction
                from metric_definitions
                order by display_order
                """,
                cancellationToken: cancellationToken))).AsList();
    }
}
