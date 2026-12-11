using System.Text;

namespace WoodRun.Core.Lua;

internal ref struct CjsonTokenizer(ReadOnlySpan<byte> json)
{
    private const string InvalidToken = "invalid token";
    private const string InvalidNumber = "invalid number";
    private const string UnexpectedEnd = "unexpected end of string";
    private const string InvalidEscape = "invalid escape code";
    private const string InvalidUnicodeEscape = "invalid unicode escape code";

    private readonly ReadOnlySpan<byte> _json = json;

    public int Position { get; private set; }

    public CjsonToken Next()
    {
        while (TypeOf(At(Position)) == CjsonTokenType.Whitespace)
        {
            Position++;
        }

        var start = Position;
        var current = At(start);
        var type = TypeOf(current);
        switch (type)
        {
            case CjsonTokenType.Error:
                return CjsonToken.Failure(start, InvalidToken);
            case CjsonTokenType.End:
                return new CjsonToken(type, start);
            case not CjsonTokenType.Unknown:
                Position++;
                return new CjsonToken(type, start);
        }

        return current switch
        {
            (byte)'"' => StringToken(),
            (byte)'-' or (>= (byte)'0' and <= (byte)'9') => NumberToken(),
            _ => WordToken(),
        };
    }

    private readonly byte At(int index) => index < _json.Length ? _json[index] : (byte)0;

    private static CjsonTokenType TypeOf(byte character) => character switch
    {
        (byte)'{' => CjsonTokenType.ObjectBegin,
        (byte)'}' => CjsonTokenType.ObjectEnd,
        (byte)'[' => CjsonTokenType.ArrayBegin,
        (byte)']' => CjsonTokenType.ArrayEnd,
        (byte)',' => CjsonTokenType.Comma,
        (byte)':' => CjsonTokenType.Colon,
        0 => CjsonTokenType.End,
        (byte)' ' or (byte)'\t' or (byte)'\r' or (byte)'\n' => CjsonTokenType.Whitespace,
        (byte)'"' or (byte)'-' or (>= (byte)'0' and <= (byte)'9') or (byte)'f' or (byte)'i' or (byte)'I' or (byte)'n' or (byte)'N' or (byte)'t' => CjsonTokenType.Unknown,
        _ => CjsonTokenType.Error,
    };

    private CjsonToken WordToken()
    {
        var start = Position;
        var rest = _json[start..];
        if (rest.StartsWith("true"u8) || rest.StartsWith("false"u8))
        {
            var value = rest[0] == (byte)'t';
            Position += value ? 4 : 5;
            return new CjsonToken(CjsonTokenType.Boolean, start, Boolean: value);
        }

        if (rest.StartsWith("null"u8))
        {
            Position += 4;
            return new CjsonToken(CjsonTokenType.Null, start);
        }

        return IsInfinityOrNan(rest) ? NumberToken() : CjsonToken.Failure(start, InvalidToken);
    }

    private static bool IsInfinityOrNan(ReadOnlySpan<byte> rest) =>
        rest.Length >= 3 && (Ascii.EqualsIgnoreCase(rest[..3], "inf"u8) || Ascii.EqualsIgnoreCase(rest[..3], "nan"u8));

    private CjsonToken NumberToken()
    {
        var start = Position;
        var length = CNumberScanner.Scan(_json[start..], out var value);
        if (length == 0)
        {
            return CjsonToken.Failure(start, InvalidNumber);
        }

        Position += length;
        return new CjsonToken(CjsonTokenType.Number, start, Number: value);
    }

    private CjsonToken StringToken()
    {
        var start = Position;
        Position++;
        var bytes = new List<byte>();
        while (At(Position) != (byte)'"')
        {
            var current = At(Position);
            if (current == 0)
            {
                return CjsonToken.Failure(Position, UnexpectedEnd);
            }

            if (current != (byte)'\\')
            {
                bytes.Add(current);
                Position++;
                continue;
            }

            if (EscapeStep(bytes) is { } failure)
            {
                return CjsonToken.Failure(Position, failure);
            }
        }

        Position++;
        return new CjsonToken(CjsonTokenType.String, start, Encoding.Latin1.GetString([.. bytes]));
    }

    private string? EscapeStep(List<byte> bytes)
    {
        var escaped = At(Position + 1) switch
        {
            (byte)'"' => (byte)'"',
            (byte)'\\' => (byte)'\\',
            (byte)'/' => (byte)'/',
            (byte)'b' => (byte)'\b',
            (byte)'f' => (byte)'\f',
            (byte)'n' => (byte)'\n',
            (byte)'r' => (byte)'\r',
            (byte)'t' => (byte)'\t',
            (byte)'u' => (byte)'u',
            _ => (byte)0,
        };
        if (escaped == (byte)'u')
        {
            return UnicodeEscape(bytes) ? null : InvalidUnicodeEscape;
        }

        if (escaped == 0)
        {
            return InvalidEscape;
        }

        bytes.Add(escaped);
        Position += 2;
        return null;
    }

    private bool UnicodeEscape(List<byte> bytes)
    {
        var codepoint = Hex4(Position + 2);
        var length = 6;
        if (codepoint < 0)
        {
            return false;
        }

        if ((codepoint & 0xF800) == 0xD800)
        {
            var low = (codepoint & 0x400) == 0 && At(Position + 6) == (byte)'\\' && At(Position + 7) == (byte)'u' ? Hex4(Position + 8) : -1;
            if (low < 0 || (low & 0xFC00) != 0xDC00)
            {
                return false;
            }

            codepoint = (((codepoint & 0x3FF) << 10) | (low & 0x3FF)) + 0x10000;
            length = 12;
        }

        Span<byte> utf8 = stackalloc byte[4];
        var written = new Rune(codepoint).EncodeToUtf8(utf8);
        foreach (var value in utf8[..written])
        {
            bytes.Add(value);
        }

        Position += length;
        return true;
    }

    private readonly int Hex4(int index)
    {
        var value = 0;
        for (var offset = 0; offset < 4; offset++)
        {
            var digit = HexDigit(At(index + offset));
            if (digit < 0)
            {
                return -1;
            }

            value = (value << 4) | digit;
        }

        return value;
    }

    private static int HexDigit(byte character) => character switch
    {
        >= (byte)'0' and <= (byte)'9' => character - '0',
        >= (byte)'a' and <= (byte)'f' => character - 'a' + 10,
        >= (byte)'A' and <= (byte)'F' => character - 'A' + 10,
        _ => -1,
    };
}
