namespace WoodRun.Core.Patterns.Translation;

internal sealed class PatternReader(string pattern)
{
    public int Position { get; set; }

    public bool AtEnd => Position >= pattern.Length;

    public char Peek(int offset = 0) => Position + offset < pattern.Length ? pattern[Position + offset] : '\0';

    public bool HasAhead(int count) => Position + count <= pattern.Length;

    public char Next()
    {
        if (AtEnd)
        {
            throw new UnsupportedRegexConstructException("unexpected end of pattern");
        }
        return pattern[Position++];
    }

    public bool StartsWith(string text) => pattern.AsSpan(Position).StartsWith(text, StringComparison.Ordinal);

    public bool TryConsume(string text)
    {
        if (!StartsWith(text))
        {
            return false;
        }
        Position += text.Length;
        return true;
    }

    public int NextCodePoint()
    {
        var first = Next();
        if (char.IsHighSurrogate(first) && char.IsLowSurrogate(Peek()))
        {
            return char.ConvertToUtf32(first, Next());
        }
        return first;
    }

    public string ReadUntil(char terminator)
    {
        var end = pattern.IndexOf(terminator, Position);
        if (end < 0)
        {
            throw new UnsupportedRegexConstructException($"missing terminator '{terminator}'");
        }
        var text = pattern[Position..end];
        Position = end + 1;
        return text;
    }

    public string ReadWhile(Func<char, bool> predicate)
    {
        var start = Position;
        while (!AtEnd && predicate(pattern[Position]))
        {
            Position++;
        }
        return pattern[start..Position];
    }
}
