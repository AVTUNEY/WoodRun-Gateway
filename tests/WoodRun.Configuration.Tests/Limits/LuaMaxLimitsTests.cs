using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.Limits;

public sealed class LuaMaxLimitsTests
{
    [Fact]
    public void Load_AcceptsLimitsWithinRange()
    {
        var configuration = TestConfiguration.LoadValid(overrides: new()
        {
            ["lua_max_req_headers"] = 1,
            ["lua_max_resp_headers"] = 100,
            ["lua_max_uri_args"] = 500,
            ["lua_max_post_args"] = 1000,
        });

        Assert.Equal(1, configuration.Runtime.MaxRequestHeaders);
        Assert.Equal(100, configuration.Runtime.MaxResponseHeaders);
        Assert.Equal(500, configuration.Runtime.MaxUriArguments);
        Assert.Equal(1000, configuration.Runtime.MaxPostArguments);
    }

    [Theory]
    [InlineData("lua_max_req_headers", 0)]
    [InlineData("lua_max_resp_headers", 0)]
    [InlineData("lua_max_uri_args", 0)]
    [InlineData("lua_max_post_args", 0)]
    [InlineData("lua_max_req_headers", 1001)]
    [InlineData("lua_max_resp_headers", 1001)]
    [InlineData("lua_max_uri_args", 1001)]
    [InlineData("lua_max_post_args", 1001)]
    public void Load_RejectsLimitsOutsideRange(string property, double limit)
    {
        var result = TestConfiguration.Load(overrides: new() { [property] = limit });

        Assert.Equal(property + " must be an integer between 1 and 1000", result.Error);
    }
}
