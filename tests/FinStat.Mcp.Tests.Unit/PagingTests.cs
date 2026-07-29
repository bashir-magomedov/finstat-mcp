using FinStat.Mcp.Tools;

namespace FinStat.Mcp.Tests.Unit;

public class PagingTests
{
    [Fact]
    public void Defaults_WhenNull()
    {
        Assert.Equal((1, Paging.DefaultPageSize), Paging.Normalize(null, null));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void PageBelowOne_BecomesOne(int page)
    {
        Assert.Equal(1, Paging.Normalize(page, null).Page);
    }

    [Theory]
    [InlineData(0, Paging.DefaultPageSize)]
    [InlineData(-1, Paging.DefaultPageSize)]
    [InlineData(1, 1)]
    [InlineData(200, 200)]
    [InlineData(1000, Paging.MaxPageSize)]
    public void PageSize_IsClamped(int requested, int expected)
    {
        Assert.Equal(expected, Paging.Normalize(null, requested).PageSize);
    }

    [Fact]
    public void ValidValues_PassThrough()
    {
        Assert.Equal((3, 25), Paging.Normalize(3, 25));
    }
}
