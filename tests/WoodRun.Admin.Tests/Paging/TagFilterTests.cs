using System.Text.Json;
using WoodRun.Admin.Paging;

namespace WoodRun.Admin.Tests.Paging;

public sealed class TagFilterTests
{
    [Fact]
    public void Parse_CommaSeparated_MatchesAll()
    {
        var filter = TagFilter.Parse("a,b");

        Assert.NotNull(filter);
        Assert.True(filter.MatchAll);
        Assert.Equal(["a", "b"], filter.Tags);
    }

    [Fact]
    public void Parse_SlashSeparated_MatchesAny()
    {
        var filter = TagFilter.Parse("a/b");

        Assert.NotNull(filter);
        Assert.False(filter.MatchAll);
    }

    [Theory]
    [InlineData("a,b/c")]
    [InlineData("")]
    [InlineData("a,,b")]
    public void Parse_InvalidSyntax_ReturnsNull(string text) => Assert.Null(TagFilter.Parse(text));

    [Theory]
    [InlineData("a,b", """{"tags":["a","b","c"]}""", true)]
    [InlineData("a,b", """{"tags":["a"]}""", false)]
    [InlineData("a/b", """{"tags":["b"]}""", true)]
    [InlineData("a/b", """{"name":"x"}""", false)]
    public void Matches_ComparesRowTags(string filterText, string row, bool expected)
    {
        var filter = TagFilter.Parse(filterText)!;

        Assert.Equal(expected, filter.Matches(JsonDocument.Parse(row).RootElement));
    }

    [Fact]
    public void Matches_NullTags_IsUnknown()
    {
        var filter = TagFilter.Parse("a")!;

        Assert.Null(filter.Matches(JsonDocument.Parse("""{"tags":null}""").RootElement));
    }
}
