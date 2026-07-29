using FinStat.Mcp.Data;
using FinStat.Mcp.Tools;

namespace FinStat.Mcp.Tests.Unit;

public class StatementResponseBuilderTests
{
    [Fact]
    public void GroupsMetricsByStatement()
    {
        var rows = new[]
        {
            new MetricValueRow("revenue", "IS", 1, 1000m),
            new MetricValueRow("total_assets", "BS", 18, 5000m),
            new MetricValueRow("cash_from_operations", "CF", 28, -200m)
        };

        var response = StatementResponseBuilder.Build(7, "Acme", 2024, rows);

        Assert.Equal(7, response.CompanyId);
        Assert.Equal("Acme", response.Company);
        Assert.Equal(2024, response.Year);
        Assert.Equal("USD thousands", response.Units);
        Assert.Equal(1000m, response.IncomeStatement["revenue"]);
        Assert.Equal(5000m, response.BalanceSheet["total_assets"]);
        Assert.Equal(-200m, response.CashFlow["cash_from_operations"]);
    }

    [Fact]
    public void OrdersMetricsByDisplayOrder()
    {
        var rows = new[]
        {
            new MetricValueRow("net_income", "IS", 10, 50m),
            new MetricValueRow("revenue", "IS", 1, 1000m),
            new MetricValueRow("gross_profit", "IS", 3, 400m)
        };

        var response = StatementResponseBuilder.Build(1, "X", 2024, rows);

        Assert.Equal(["revenue", "gross_profit", "net_income"], response.IncomeStatement.Keys);
    }

    [Fact]
    public void EmptyRows_ProduceEmptySections()
    {
        var response = StatementResponseBuilder.Build(1, "X", 2024, []);

        Assert.Empty(response.IncomeStatement);
        Assert.Empty(response.BalanceSheet);
        Assert.Empty(response.CashFlow);
    }

    [Fact]
    public void UnknownStatement_Throws()
    {
        var rows = new[] { new MetricValueRow("revenue", "XX", 1, 1m) };

        Assert.Throws<InvalidOperationException>(() => StatementResponseBuilder.Build(1, "X", 2024, rows));
    }
}
