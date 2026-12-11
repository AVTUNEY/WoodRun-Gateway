namespace WoodRun.Llm.Streaming;

public sealed class JsonArrayIterator
{
    private const string ReachedEnd = "Iterator has reached end of input";
    private const string InvalidStart = "Invalid start: expected '['";

    private JsonArrayIterator(JsonArrayIteratorState state) => State = state;

    public JsonArrayIteratorState State { get; }

    public static LlmResult<JsonArrayIterator> Create(string input, JsonArrayIteratorState? previous = null)
    {
        ArgumentNullException.ThrowIfNull(input);
        var state = previous ?? new JsonArrayIteratorState { Input = input };
        if (state.Eof)
        {
            return LlmResults.Fail<JsonArrayIterator>(ReachedEnd);
        }

        if (previous is not null)
        {
            state.Input = string.Concat(state.Input.AsSpan(state.Position), input);
            state.Position = 0;
        }

        if (!state.Started)
        {
            SkipWhitespace(state);
            if (state.Position >= state.Input.Length || state.Input[state.Position] != '[')
            {
                return LlmResults.Fail<JsonArrayIterator>(InvalidStart);
            }

            state.Started = true;
            state.Position++;
        }

        SkipWhitespace(state);
        return LlmResults.Ok<JsonArrayIterator>(new JsonArrayIterator(state));
    }

    public string? Next()
    {
        var scanner = new JsonArrayScanner(State);
        var element = scanner.Scan();
        if (element is null)
        {
            State.Position = scanner.Start;
        }

        return element;
    }

    private static void SkipWhitespace(JsonArrayIteratorState state)
    {
        while (state.Position < state.Input.Length && IsLuaSpace(state.Input[state.Position]))
        {
            state.Position++;
        }
    }

    internal static bool IsLuaSpace(char character) => character is ' ' or '\t' or '\n' or '\v' or '\f' or '\r';
}
