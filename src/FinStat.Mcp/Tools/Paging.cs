namespace FinStat.Mcp.Tools;

public static class Paging
{
    public const int DefaultPageSize = 50;
    public const int MaxPageSize = 200;

    public static (int Page, int PageSize) Normalize(int? page, int? pageSize) =>
        (page is null or < 1 ? 1 : page.Value,
         pageSize is null or < 1 ? DefaultPageSize : Math.Min(pageSize.Value, MaxPageSize));
}
