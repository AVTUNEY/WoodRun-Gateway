using WoodRun.Pdk.Requests;

namespace WoodRun.Pdk.Tests.Requests;

public sealed class QueryArgsTests
{
    [Fact]
    public void An_argument_without_a_value_is_a_flag()
    {
        var value = QueryArgs.Parse("apikey&other=1").Get("apikey");

        Assert.False(value.IsMissing);
        Assert.Null(value.Text);
        Assert.Single(value.Values);
    }

    [Fact]
    public void Repeated_arguments_keep_every_value_in_order()
    {
        var value = QueryArgs.Parse("a=1&a=&a=3").Get("a");

        Assert.True(value.IsMultiple);
        Assert.Equal(["1", "", "3"], value.Values);
    }

    [Fact]
    public void Names_and_values_are_unescaped_with_plus_as_space()
    {
        var value = QueryArgs.Parse("my+key=a%20b+c%2F%zz").Get("my key");

        Assert.Equal("a b c/%zz", value.Text);
    }

    [Fact]
    public void Parsing_stops_after_the_maximum_number_of_arguments()
    {
        var query = string.Join('&', Enumerable.Range(0, 120).Select(static index => $"k{index}=v"));

        var arguments = QueryArgs.Parse(query).Arguments;

        Assert.Equal(QueryArgs.DefaultMaximum, arguments.Count);
        Assert.True(QueryArgs.Parse(query).Get("k100").IsMissing);
    }

    [Fact]
    public void Empty_names_are_skipped()
    {
        Assert.Empty(QueryArgs.Parse("=value&&").Arguments);
    }
}
