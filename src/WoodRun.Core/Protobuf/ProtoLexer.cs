using System.Text;

namespace WoodRun.Core.Protobuf;

internal sealed class ProtoLexer(string fileName, string source)
{
    private int _position;
    private int _line = 1;

    public string FileName { get; } = fileName;

    public List<ProtoToken> ReadAll()
    {
        var tokens = new List<ProtoToken>();
        while (true)
        {
            SkipTrivia();
            if (_position >= source.Length)
            {
                tokens.Add(new ProtoToken(ProtoTokenKind.End, "", _line));
                return tokens;
            }

            tokens.Add(ReadToken());
        }
    }

    private ProtoToken ReadToken()
    {
        var current = source[_position];
        if (char.IsAsciiLetter(current) || current == '_')
        {
            return new ProtoToken(ProtoTokenKind.Identifier, ReadWhile(static character => char.IsAsciiLetterOrDigit(character) || character == '_'), _line);
        }

        if (char.IsAsciiDigit(current) || (current == '.' && char.IsAsciiDigit(Peek(1))))
        {
            return new ProtoToken(ProtoTokenKind.Number, ReadNumber(), _line);
        }

        if (current is '"' or '\'')
        {
            return new ProtoToken(ProtoTokenKind.String, ReadString(current), _line);
        }

        _position++;
        return new ProtoToken(ProtoTokenKind.Symbol, current.ToString(), _line);
    }

    private char Peek(int offset) => _position + offset < source.Length ? source[_position + offset] : '\0';

    private string ReadWhile(Func<char, bool> accepts)
    {
        var start = _position;
        while (_position < source.Length && accepts(source[_position]))
        {
            _position++;
        }

        return source[start.._position];
    }

    private string ReadNumber()
    {
        var start = _position;
        while (_position < source.Length)
        {
            var character = source[_position];
            var signedExponent = character is '+' or '-' && source[_position - 1] is 'e' or 'E' && !IsHexLiteral(start);
            if (!char.IsAsciiLetterOrDigit(character) && character != '.' && !signedExponent)
            {
                break;
            }

            _position++;
        }

        return source[start.._position];
    }

    private bool IsHexLiteral(int start) =>
        _position - start >= 2 && source[start] == '0' && source[start + 1] is 'x' or 'X';

    private string ReadString(char quote)
    {
        _position++;
        var text = new StringBuilder();
        while (_position < source.Length && source[_position] != quote)
        {
            var character = source[_position];
            if (character == '\n')
            {
                throw Error("unfinished string");
            }

            if (character == '\\')
            {
                text.Append(ReadEscape());
                continue;
            }

            text.Append(character);
            _position++;
        }

        if (_position >= source.Length)
        {
            throw Error("unfinished string");
        }

        _position++;
        return text.ToString();
    }

    private string ReadEscape()
    {
        var escaped = Peek(1);
        _position += 2;
        return escaped switch
        {
            'a' => "\a",
            'b' => "\b",
            'f' => "\f",
            'n' => "\n",
            'r' => "\r",
            't' => "\t",
            'v' => "\v",
            'x' or 'X' => ((char)ReadDigits(16, 2)).ToString(),
            >= '0' and <= '7' => OctalEscape(),
            _ => escaped.ToString(),
        };
    }

    private string OctalEscape()
    {
        _position--;
        return ((char)ReadDigits(8, 3)).ToString();
    }

    private int ReadDigits(int radix, int maximum)
    {
        var value = 0;
        for (var count = 0; count < maximum && _position < source.Length; count++)
        {
            var character = source[_position];
            var digit = char.IsAsciiHexDigit(character) ? Convert.ToInt32(character.ToString(), 16) : radix;
            if (digit >= radix)
            {
                break;
            }

            value = (value * radix) + digit;
            _position++;
        }

        return value;
    }

    private void SkipTrivia()
    {
        while (_position < source.Length)
        {
            var current = source[_position];
            if (current == '\n')
            {
                _line++;
                _position++;
            }
            else if (char.IsWhiteSpace(current))
            {
                _position++;
            }
            else if (current == '/' && Peek(1) == '/')
            {
                SkipUntil("\n", includeTerminator: false);
            }
            else if (current == '/' && Peek(1) == '*')
            {
                _position += 2;
                SkipUntil("*/", includeTerminator: true);
            }
            else
            {
                return;
            }
        }
    }

    private void SkipUntil(string terminator, bool includeTerminator)
    {
        var end = source.IndexOf(terminator, _position, StringComparison.Ordinal);
        var stop = end < 0 ? source.Length : end + (includeTerminator ? terminator.Length : 0);
        for (var index = _position; index < stop; index++)
        {
            _line += source[index] == '\n' ? 1 : 0;
        }

        _position = stop;
    }

    private ProtoSyntaxException Error(string message) => new($"{FileName}:{_line}: {message}");
}
