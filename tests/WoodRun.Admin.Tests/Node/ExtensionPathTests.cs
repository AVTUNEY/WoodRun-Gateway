using WoodRun.Admin.Node;

namespace WoodRun.Admin.Tests.Node;

public sealed class ExtensionPathTests
{
    [Fact]
    public void Literal_path_matches_without_parameters()
    {
        Assert.True(ExtensionPath.TryMatch("/metrics", ["metrics"], out var parameters));
        Assert.Null(parameters);
    }

    [Fact]
    public void Parameters_are_unescaped()
    {
        Assert.True(ExtensionPath.TryMatch("/proxy-cache/:plugin_id/caches/:cache_key", ["proxy-cache", "abc", "caches", "a%2Fb"], out var parameters));
        Assert.Equal("abc", parameters!["plugin_id"]);
        Assert.Equal("a/b", parameters["cache_key"]);
    }

    [Theory]
    [InlineData("/proxy-cache/:cache_key", new[] { "proxy-cache" })]
    [InlineData("/proxy-cache/:cache_key", new[] { "proxy-cache", "a", "b" })]
    [InlineData("/proxy-cache/:id/caches/:key", new[] { "proxy-cache", "a", "other", "b" })]
    [InlineData("/metrics", new[] { "Metrics" })]
    public void Different_shapes_do_not_match(string template, string[] segments) =>
        Assert.False(ExtensionPath.TryMatch(template, segments, out _));
}
