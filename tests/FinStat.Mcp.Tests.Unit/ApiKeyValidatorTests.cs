using FinStat.Mcp.Auth;

namespace FinStat.Mcp.Tests.Unit;

public class ApiKeyValidatorTests
{
    [Fact]
    public void MatchingKey_ReturnsTrue()
    {
        Assert.True(ApiKeyValidator.Matches("secret-key", "secret-key"));
    }

    [Theory]
    [InlineData("wrong-key")]
    [InlineData("secret-key ")]
    [InlineData("Secret-Key")]
    [InlineData("secret")]
    [InlineData("")]
    [InlineData(null)]
    public void NonMatchingKey_ReturnsFalse(string? provided)
    {
        Assert.False(ApiKeyValidator.Matches("secret-key", provided));
    }
}
