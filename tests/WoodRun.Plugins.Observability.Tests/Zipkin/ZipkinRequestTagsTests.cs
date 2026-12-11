using Microsoft.Extensions.Primitives;
using WoodRun.Plugins.Observability.Zipkin;

namespace WoodRun.Plugins.Observability.Tests.Zipkin;

public sealed class ZipkinRequestTagsTests
{
    [Theory(DisplayName = "request_tags parse parses simple case, swallowing spaces")]
    [InlineData("foo=bar")]
    [InlineData("foo=  bar")]
    [InlineData("foo =bar")]
    [InlineData("foo  =  bar")]
    [InlineData("   foo =  bar")]
    [InlineData("foo = bar   ")]
    [InlineData("  foo = bar   ")]
    public void Parses_simple_case(string header) =>
        Assert.Equal(Tags(("foo", "bar")), Parse(header).Tags);

    [Fact(DisplayName = "request_tags parse rejects invalid tags, keeping valid ones")]
    public void Rejects_invalid_tags()
    {
        var (tags, error) = Parse("foobar;foo=;=bar;keep=true;=");

        Assert.Equal(Tags(("keep", "true")), tags);
        Assert.Equal("Could not parse the following Zipkin tags: foobar, foo=, =bar, =", error);
    }

    [Fact(DisplayName = "request_tags parse allows spaces on values, but not on keys")]
    public void Allows_spaces_on_values_only()
    {
        Assert.Equal(Tags(("foo", "bar baz")), Parse("foo=bar baz").Tags);
        var (tags, error) = Parse("foo bar=baz");

        Assert.Empty(tags);
        Assert.Equal("Could not parse the following Zipkin tags: foo bar=baz", error);
    }

    [Theory(DisplayName = "request_tags parse parses multiple tags separated by semicolons, swallowing spaces")]
    [InlineData("foo=bar;baz=qux")]
    [InlineData("foo  =bar;baz=qux")]
    [InlineData("foo=  bar;baz=qux")]
    [InlineData("  foo=bar  ;baz=qux")]
    [InlineData("foo  =  bar  ;baz=qux")]
    [InlineData("  foo  =  bar  ;baz=qux")]
    [InlineData("  foo  =  bar  ;baz =qux")]
    [InlineData("  foo  =  bar  ;baz  = qux")]
    [InlineData("  foo  =  bar  ;baz  =  qux")]
    public void Parses_multiple_tags(string header) =>
        Assert.Equal(Tags(("foo", "bar"), ("baz", "qux")), Parse(header).Tags);

    [Fact(DisplayName = "request_tags parse swallows empty tags between semicolons silently")]
    public void Swallows_empty_tags()
    {
        var (tags, error) = Parse(";;foo=bar;;;;baz=qux;;");

        Assert.Equal(Tags(("foo", "bar"), ("baz", "qux")), tags);
        Assert.Null(error);
    }

    [Fact(DisplayName = "request_tags parse parses multiple tags separated by semicolons, in an array")]
    public void Parses_header_arrays() =>
        Assert.Equal(Tags(("foo", "bar"), ("baz", "qux"), ("quux", "quuz")), Parse(new StringValues(["foo=bar;baz=qux", "quux=quuz"])).Tags);

    private static (Dictionary<string, string> Tags, string? Error) Parse(StringValues header)
    {
        var tags = new Dictionary<string, string>(StringComparer.Ordinal);
        var error = ZipkinRequestTags.Parse(header, tags);
        return (tags, error);
    }

    private static Dictionary<string, string> Tags(params (string Name, string Value)[] tags) =>
        tags.ToDictionary(static tag => tag.Name, static tag => tag.Value, StringComparer.Ordinal);
}
