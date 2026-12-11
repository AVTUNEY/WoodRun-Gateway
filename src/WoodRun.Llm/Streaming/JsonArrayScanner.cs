namespace WoodRun.Llm.Streaming;

internal sealed class JsonArrayScanner(JsonArrayIteratorState state)
{
    private static readonly char[] _luaSpaces = [' ', '\t', '\n', '\v', '\f', '\r'];

    private int _braces;
    private int _brackets;
    private bool _inString;
    private bool _escapeNext;

    public int Start { get; private set; } = state.Position;

    public string? Scan()
    {
        var input = state.Input;
        var length = input.Length;
        while (state.Position < length)
        {
            var character = input[state.Position];
            Track(character);
            var delimiter = _inString ? -1 : Delimiter(character, length);
            if (delimiter >= 0 && Start < length - 1 && delimiter >= Start)
            {
                state.Position++;
                var element = input[Start..(delimiter + 1)].Trim(_luaSpaces);
                if (element.Length > 0)
                {
                    return element;
                }
            }

            state.Position++;
        }

        return null;
    }

    private void Track(char character)
    {
        if (character == '"' && !_escapeNext)
        {
            _inString = !_inString;
        }

        _escapeNext = character == '\\' && !_escapeNext;
    }

    private int Delimiter(char character, int length)
    {
        switch (character)
        {
            case '{':
                _braces++;
                return -1;
            case '}':
                _braces--;
                return -1;
            case '[':
                _brackets++;
                return -1;
            case ']':
                _brackets--;
                if (_braces == 0 && _brackets == -1)
                {
                    state.Eof = true;
                    return state.Position - 1;
                }

                return -1;
            case ',' when _braces == 0 && _brackets == 0:
                if (state.Position == 0)
                {
                    Start = 1;
                }

                return state.Position - 1;
            default:
                return _braces == 0 && _brackets == 0 && state.Position == length - 1 ? state.Position : -1;
        }
    }
}
