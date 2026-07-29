using FinStat.Mcp.Auth;

namespace FinStat.Mcp.Tests.Unit;

public class AuthSettingsTests
{
    [Theory]
    [InlineData("ApiKey")]
    [InlineData("apikey")]
    [InlineData(" APIKEY ")]
    public void ApiKeyMode_WithKey_Resolves(string mode)
    {
        var settings = AuthSettings.Resolve(mode, "secret");

        Assert.Equal(AuthMode.ApiKey, settings.Mode);
        Assert.Equal("secret", settings.ApiKey);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ApiKeyMode_WithoutKey_Throws(string? apiKey)
    {
        Assert.Throws<InvalidOperationException>(() => AuthSettings.Resolve("ApiKey", apiKey));
    }

    [Theory]
    [InlineData("None")]
    [InlineData("none")]
    public void NoneMode_Resolves(string mode)
    {
        var settings = AuthSettings.Resolve(mode, null);

        Assert.Equal(AuthMode.None, settings.Mode);
        Assert.Null(settings.ApiKey);
    }

    [Fact]
    public void NoneMode_WithKeySet_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => AuthSettings.Resolve("None", "secret"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void MissingMode_Throws(string? mode)
    {
        var ex = Assert.Throws<InvalidOperationException>(() => AuthSettings.Resolve(mode, null));

        Assert.Contains("Auth:Mode is not configured", ex.Message);
    }

    [Fact]
    public void UnknownMode_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => AuthSettings.Resolve("oauth", null));
    }
}
