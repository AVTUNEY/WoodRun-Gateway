using WoodRun.Plugins.Transform.GrpcGateway;

namespace WoodRun.Plugins.Transform.Tests.GrpcGateway;

public sealed class GrpcGatewayPathTemplateTests
{
    [Theory]
    [InlineData("/v1/messages/{greeting}", "/v1/messages/john", "john")]
    [InlineData("/v1/messages/{greeting=*}", "/v1/messages/john", "john")]
    [InlineData("/v1/messages/legacy/{greeting=**}", "/v1/messages/legacy/a/b", "a/b")]
    [InlineData("/v1/{name=shelves/" + "*}/books", "/v1/shelves/1/books", "shelves/1")]
    public void Captures_variables(string template, string path, string value)
    {
        var (pattern, error, names) = GrpcGatewayPathTemplate.Compile(template);

        Assert.Null(error);
        var match = pattern!.Match(path);
        Assert.True(match.Success);
        Assert.Equal(value, match.Groups[1].Value);
        Assert.Single(names);
    }

    [Theory]
    [InlineData("/v1/messages/{greeting}", "/v1/messages/a/b")]
    [InlineData("/v1/messages/{greeting}", "/v1/messages/")]
    [InlineData("/v1/echo", "/v1/echo/")]
    public void Rejects_paths_outside_the_template(string template, string path) =>
        Assert.DoesNotMatch(GrpcGatewayPathTemplate.Compile(template).Pattern!, path);

    [Fact]
    public void Treats_literal_dots_as_regex_wildcards_like_the_reference() =>
        Assert.Matches(GrpcGatewayPathTemplate.Compile("/v1/a.b").Pattern!, "/v1/aXb");

    [Fact]
    public void Reports_templates_that_do_not_compile()
    {
        var (pattern, error, _) = GrpcGatewayPathTemplate.Compile("/v1/(broken");

        Assert.Null(pattern);
        Assert.NotNull(error);
    }
}
