using Dapper;
using FinStat.Mcp.Data;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;

namespace FinStat.Mcp.Tests.Integration;

[Collection("postgres")]
public sealed class DataConsistencyTests(PostgresFixture postgres)
{
    private DbUpDatabaseMigrator Migrator =>
        new(postgres.ConnectionString, NullLogger<DbUpDatabaseMigrator>.Instance);

    [Fact]
    public void Migration_IsIdempotent_WhenReplayed()
    {
        Migrator.MigrateAndSeed();
        Migrator.MigrateAndSeed();

        using var connection = new NpgsqlConnection(postgres.ConnectionString);
        Assert.Equal(5, connection.ExecuteScalar<int>("select count(*) from companies"));
        Assert.Equal(33, connection.ExecuteScalar<int>("select count(*) from metric_definitions"));
        Assert.Equal(495, connection.ExecuteScalar<int>("select count(*) from financial_statement_values"));
    }

    [Fact]
    public async Task AllSeededStatements_SatisfyAccountingIdentities()
    {
        Migrator.MigrateAndSeed();

        await using var connection = new NpgsqlConnection(postgres.ConnectionString);
        var rows = await connection.QueryAsync<(int CompanyId, int Year, string MetricCode, decimal Value)>(
            "select company_id, year, metric_code, value from financial_statement_values");

        var statements = rows
            .GroupBy(r => (r.CompanyId, r.Year))
            .ToDictionary(g => g.Key, g => g.ToDictionary(r => r.MetricCode, r => r.Value));
        Assert.Equal(15, statements.Count);

        foreach (((int companyId, int year), var m) in statements)
        {
            string at = $"company {companyId}, year {year}";

            // Income statement chain
            Assert.True(m["gross_profit"] == m["revenue"] - m["cost_of_sales"], $"gross_profit identity at {at}");
            Assert.True(m["operating_profit"] == m["gross_profit"] - m["operating_expenses"], $"operating_profit identity at {at}");
            Assert.True(m["profit_before_tax"] == m["operating_profit"] - m["finance_costs"], $"profit_before_tax identity at {at}");
            Assert.True(m["net_income"] == m["profit_before_tax"] - m["income_tax_expense"], $"net_income identity at {at}");

            // Balance sheet
            Assert.True(m["total_current_assets"] == m["cash_and_equivalents"] + m["trade_receivables"] + m["inventory"], $"current assets sum at {at}");
            Assert.True(m["total_noncurrent_assets"] == m["property_plant_equipment"] + m["intangible_assets"], $"noncurrent assets sum at {at}");
            Assert.True(m["total_assets"] == m["total_current_assets"] + m["total_noncurrent_assets"], $"total assets sum at {at}");
            Assert.True(m["total_current_liabilities"] == m["trade_payables"] + m["short_term_debt"], $"current liabilities sum at {at}");
            Assert.True(m["total_noncurrent_liabilities"] == m["long_term_debt"], $"noncurrent liabilities sum at {at}");
            Assert.True(m["total_liabilities"] == m["total_current_liabilities"] + m["total_noncurrent_liabilities"], $"total liabilities sum at {at}");
            Assert.True(m["total_equity"] == m["share_capital"] + m["retained_earnings"], $"equity composition at {at}");
            Assert.True(m["total_assets"] == m["total_liabilities"] + m["total_equity"], $"balance sheet balances at {at}");

            // Cash flow chain, tied back to the balance sheet
            Assert.True(m["net_change_in_cash"] == m["cash_from_operations"] + m["cash_from_investing"] + m["cash_from_financing"], $"net change sum at {at}");
            Assert.True(m["cash_end_period"] == m["cash_beginning_period"] + m["net_change_in_cash"], $"cash chain at {at}");
            Assert.True(m["cash_and_equivalents"] == m["cash_end_period"], $"cash ties to balance sheet at {at}");

            // Cross-year continuity
            if (statements.TryGetValue((companyId, year - 1), out var prev))
            {
                Assert.True(m["cash_beginning_period"] == prev["cash_end_period"], $"cash continuity at {at}");
                Assert.True(m["total_equity"] == prev["total_equity"] + m["net_income"], $"equity roll-forward at {at}");
            }
        }
    }
}
