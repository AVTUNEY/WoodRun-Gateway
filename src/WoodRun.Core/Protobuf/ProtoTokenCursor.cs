using System.Globalization;
using System.Text;

namespace WoodRun.Core.Protobuf;

internal sealed class ProtoTokenCursor(string fileName, List<ProtoToken> tokens)
{
    private int _index;

    public string FileName { get; } = fileName;

    public ProtoToken Current => tokens[_index];

    public ProtoToken PeekAhead(int offset) => tokens[Math.Min(_index + offset, tokens.Count - 1)];

    public bool AtEnd => Current.Kind == ProtoTokenKind.End;

    public ProtoToken Next()
    {
        var token = Current;
        if (!AtEnd)
        {
            _index++;
        }

        return token;
    }

    public bool TryConsume(char symbol)
    {
        if (!Current.IsSymbol(symbol))
        {
            return false;
        }

        _index++;
        return true;
    }

    public bool TryConsumeWord(string word)
    {
        if (!Current.IsWord(word))
        {
            return false;
        }

        _index++;
        return true;
    }

    public void Expect(char symbol)
    {
        if (!TryConsume(symbol))
        {
            throw Error($"'{symbol}' expected");
        }
    }

    public string Identifier()
    {
        if (Current.Kind != ProtoTokenKind.Identifier)
        {
            throw Error("identifier expected");
        }

        return Next().Text;
    }

    public string FullIdentifier()
    {
        var name = new StringBuilder();
        if (TryConsume('.'))
        {
            name.Append('.');
        }

        name.Append(Identifier());
        while (Current.IsSymbol('.') && PeekAhead(1).Kind == ProtoTokenKind.Identifier)
        {
            Next();
            name.Append('.').Append(Identifier());
        }

        return name.ToString();
    }

    public string QuotedString()
    {
        if (Current.Kind != ProtoTokenKind.String)
        {
            throw Error("string expected");
        }

        var text = new StringBuilder(Next().Text);
        while (Current.Kind == ProtoTokenKind.String)
        {
            text.Append(Next().Text);
        }

        return text.ToString();
    }

    public long Integer()
    {
        var negative = TryConsume('-');
        if (Current.Kind != ProtoTokenKind.Number || !TryParseInteger(Current.Text, out var value))
        {
            throw Error("integer expected");
        }

        Next();
        return negative ? -value : value;
    }

    public void SkipStatement()
    {
        while (!AtEnd && !TryConsume(';'))
        {
            Next();
        }
    }

    public static bool TryParseInteger(string text, out long value)
    {
        if (text.Length > 2 && text[0] == '0' && text[1] is 'x' or 'X')
        {
            return long.TryParse(text.AsSpan(2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out value);
        }

        if (text.Length > 1 && text[0] == '0' && text.All(static character => character is >= '0' and <= '7'))
        {
            value = Convert.ToInt64(text, 8);
            return true;
        }

        return long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);
    }

    public ProtoSyntaxException Error(string message) =>
        new($"{FileName}:{Current.Line}: {message} near '{Current.Text}'");
}
