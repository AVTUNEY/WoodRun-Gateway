using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.Limits;

public sealed class UpstreamKeepaliveTests
{
    [Fact]
    public void Load_AcceptsKeepaliveProperties()
    {
        var configuration = TestConfiguration.LoadValid(overrides: new()
        {
            ["upstream_keepalive_pool_size"] = 10,
            ["upstream_keepalive_max_requests"] = 20,
            ["upstream_keepalive_idle_timeout"] = 30,
        });

        Assert.Equal(10, configuration.Proxy.UpstreamKeepalivePoolSize);
        Assert.Equal(20, configuration.Proxy.UpstreamKeepaliveMaxRequests);
        Assert.Equal(30, configuration.Proxy.UpstreamKeepaliveIdleTimeout);
    }

    [Theory]
    [InlineData("upstream_keepalive_pool_size")]
    [InlineData("upstream_keepalive_max_requests")]
    [InlineData("upstream_keepalive_idle_timeout")]
    public void Load_AcceptsZero(string property)
    {
        var configuration = TestConfiguration.LoadValid(overrides: new() { [property] = 0 });

        Assert.Equal(0, configuration.Number(property));
    }

    [Theory]
    [InlineData("upstream_keepalive_pool_size")]
    [InlineData("upstream_keepalive_max_requests")]
    [InlineData("upstream_keepalive_idle_timeout")]
    public void Load_RejectsNegativeValues(string property)
    {
        var result = TestConfiguration.Load(overrides: new() { [property] = -1 });

        Assert.Null(result.Configuration);
        Assert.Equal(property + " must be 0 or greater", result.Error);
    }
}
