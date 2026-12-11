using WoodRun.Llm.Streaming;

namespace WoodRun.Llm.Tests.Streaming;

public sealed class JsonArrayIteratorTests
{
    [Theory(DisplayName = "json_array_iterator splits complete arrays")]
    [InlineData("[1, 2, 3, 4]", new[] { "1", "2", "3", "4" })]
    [InlineData("""["hello", "world"]""", new[] { "\"hello\"", "\"world\"" })]
    [InlineData("""[{"name": "John"}, {"name": "Jane"}]""", new[] { """{"name": "John"}""", """{"name": "Jane"}""" })]
    [InlineData("[[1, 2], [3, 4]]", new[] { "[1, 2]", "[3, 4]" })]
    [InlineData("  [  1  ,  2  ]  ", new[] { "1", "2" })]
    [InlineData("[]", new string[0])]
    [InlineData("""["{"special": "\"quoted\""}", "[1,2]"]""", new[] { "\"{\"special\": \"\\\"quoted\\\"\"}\"", "\"[1,2]\"" })]
    [InlineData("""[{"users": [{"id": 1, "name": "John"}, {"id": 2, "name": "Jane"}]}, {"status": "active"}]""", new[] { """{"users": [{"id": 1, "name": "John"}, {"id": 2, "name": "Jane"}]}""", """{"status": "active"}""" })]
    public void Splits_arrays(string input, string[] expected) => Assert.Equal(expected, Collect(input));

    [Fact(DisplayName = "json_array_iterator should handle split within string")]
    public void Handles_split_strings()
    {
        var state = new JsonArrayIteratorState();

        Assert.Null(Iterator("[\"hel", state).Next());
        Assert.Equal("\"hello\"", Iterator("lo\"]", state).Next());
    }

    [Fact(DisplayName = "json_array_iterator should handle split within escaped characters")]
    public void Handles_split_escapes()
    {
        var state = new JsonArrayIteratorState();

        Assert.Null(Iterator("[\"he\\", state).Next());
        Assert.Equal("\"he\\\\nllo\"", Iterator("\\nllo\"]", state).Next());
    }

    [Theory(DisplayName = "json_array_iterator should handle split between braces and brackets")]
    [InlineData("""[{"name": "Jo""", """hn"}, {"age": 30}]""", """{"name": "John"}""", """{"age": 30}""")]
    [InlineData("[[1, 2", "], [3, 4]]", "[1, 2]", "[3, 4]")]
    public void Handles_split_structures(string first, string second, string firstElement, string secondElement)
    {
        var state = new JsonArrayIteratorState();

        Assert.Null(Iterator(first, state).Next());
        var iterator = Iterator(second, state);
        Assert.Equal(firstElement, iterator.Next());
        Assert.Equal(secondElement, iterator.Next());
    }

    [Fact(DisplayName = "json_array_iterator should handle split at comma")]
    public void Handles_split_at_comma()
    {
        var state = new JsonArrayIteratorState();

        Assert.Equal("1", Iterator("[1,", state).Next());
        Assert.Equal("2", Iterator(" 2]", state).Next());
    }

    [Fact(DisplayName = "json_array_iterator should not split between literal comma")]
    public void Keeps_commas_inside_strings()
    {
        var state = new JsonArrayIteratorState();
        var iterator = Iterator("""[{"message":"hello world"}, {"message":"goodbye,""", state);

        Assert.Equal("""{"message":"hello world"}""", iterator.Next());
        Assert.Null(iterator.Next());
        Assert.Equal("""{"message":"goodbye, world"}""", Iterator(""" world"}]""", state).Next());
    }

    [Fact(DisplayName = "json_array_iterator should handle split within complex nested structure")]
    public void Handles_split_nested_structures()
    {
        var state = new JsonArrayIteratorState();

        Assert.Null(Iterator("""[{"users": [{"id": 1""", state).Next());
        Assert.Equal("""{"users": [{"id": 1, "name": "John"}]}""", Iterator(", \"name\": \"John\"}]}, {\"status\": \"", state).Next());
        Assert.Equal("""{"status": "active"}""", Iterator("""active"}]""", state).Next());
    }

    [Fact(DisplayName = "json_array_iterator should error on invalid start")]
    public void Rejects_invalid_start() =>
        Assert.Equal("Invalid start: expected '['", JsonArrayIterator.Create("{1, 2, 3}").Error);

    private static List<string> Collect(string input)
    {
        var iterator = JsonArrayIterator.Create(input).Value!;
        var elements = new List<string>();
        while (iterator.Next() is { } element)
        {
            elements.Add(element);
        }

        return elements;
    }

    private static JsonArrayIterator Iterator(string input, JsonArrayIteratorState state) => JsonArrayIterator.Create(input, state).Value!;
}
