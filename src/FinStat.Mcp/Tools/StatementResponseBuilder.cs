using FinStat.Mcp.Data;

namespace FinStat.Mcp.Tools;

public sealed record FinancialStatementResponse(
    int CompanyId,
    string Company,
    int Year,
    string Units,
    Dictionary<string, decimal> IncomeStatement,
    Dictionary<string, decimal> BalanceSheet,
    Dictionary<string, decimal> CashFlow);

public static class StatementResponseBuilder
{
    public const string Units = "USD thousands";

    public static FinancialStatementResponse Build(
        int companyId, string company, int year, IEnumerable<MetricValueRow> rows)
    {
        Dictionary<string, decimal> incomeStatement = [];
        Dictionary<string, decimal> balanceSheet = [];
        Dictionary<string, decimal> cashFlow = [];

        foreach (MetricValueRow row in rows.OrderBy(r => r.DisplayOrder))
        {
            Dictionary<string, decimal> section = row.Statement switch
            {
                "IS" => incomeStatement,
                "BS" => balanceSheet,
                "CF" => cashFlow,
                _ => throw new InvalidOperationException($"Unknown statement '{row.Statement}' for metric '{row.MetricCode}'.")
            };
            section[row.MetricCode] = row.Value;
        }

        return new FinancialStatementResponse(companyId, company, year, Units, incomeStatement, balanceSheet, cashFlow);
    }
}
