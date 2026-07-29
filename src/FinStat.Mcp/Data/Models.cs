namespace FinStat.Mcp.Data;

public sealed record CompanySummary(
    int Id,
    string Name,
    string? EngName,
    string RegistrationNumber,
    string Country,
    string? Sector);

public sealed record CompanyDetail(
    int Id,
    string RegistrationNumber,
    string Country,
    string Name,
    string? EngName,
    string? Sector,
    string? Industry,
    string? Description,
    string? Website,
    int? FoundedYear,
    int? Employees,
    string Currency,
    int FiscalYearEndMonth);

public sealed record MetricValueRow(
    string MetricCode,
    string Statement,
    int DisplayOrder,
    decimal Value);

public sealed record MetricDefinitionRow(
    string MetricCode,
    string Statement,
    int DisplayOrder,
    string DisplayName,
    string Meaning,
    string Direction);
