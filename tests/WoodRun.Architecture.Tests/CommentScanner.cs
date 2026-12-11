namespace WoodRun.Architecture.Tests;

public sealed class CommentScanner
{
    private readonly string _source;
    private readonly List<int> _commentLines = [];
    private int _position;
    private int _line = 1;

    private CommentScanner(string source)
    {
        _source = source;
    }

    public static IReadOnlyList<int> FindCommentLines(string source)
    {
        var scanner = new CommentScanner(source);
        scanner.ScanCode(stopAtClosingBrace: false);
        return scanner._commentLines;
    }

    private char Current => _source[_position];

    private char Peek(int offset = 1) => _position + offset < _source.Length ? _source[_position + offset] : '\0';

    private void ScanCode(bool stopAtClosingBrace)
    {
        var depth = 0;
        while (_position < _source.Length)
        {
            if (stopAtClosingBrace && Current == '}' && depth == 0)
            {
                return;
            }

            depth += Current switch { '{' => 1, '}' => -1, _ => 0 };
            ScanToken();
        }
    }

    private void ScanToken()
    {
        if (Current == '/' && Peek() is '/' or '*')
        {
            RecordComment();
        }
        else if (Current == '#' && IsRegionDirective())
        {
            _commentLines.Add(_line);
            Advance();
        }
        else if (Current == '\'')
        {
            SkipCharLiteral();
        }
        else if (StringPrefixLength() is var prefix and > 0)
        {
            SkipString(prefix);
        }
        else
        {
            Advance();
        }
    }

    private void RecordComment()
    {
        _commentLines.Add(_line);
        var isBlock = Peek() == '*';
        _position += 2;
        while (_position < _source.Length)
        {
            if (!isBlock && Current == '\n')
            {
                return;
            }

            if (isBlock && Current == '*' && Peek() == '/')
            {
                _position += 2;
                return;
            }

            Advance();
        }
    }

    private bool IsRegionDirective()
    {
        var lineStart = _source.LastIndexOf('\n', Math.Max(_position - 1, 0)) + 1;
        var before = _source.AsSpan(lineStart, _position - lineStart);
        var after = _source.AsSpan(_position + 1);
        return before.IsWhiteSpace()
            && (after.StartsWith("region", StringComparison.Ordinal) || after.StartsWith("endregion", StringComparison.Ordinal));
    }

    private void SkipCharLiteral()
    {
        Advance();
        while (_position < _source.Length && Current != '\'' && Current != '\n')
        {
            _position += Current == '\\' ? 2 : 1;
        }

        Advance();
    }

    private int StringPrefixLength()
    {
        var length = 0;
        while (Peek(length) is '$' or '@' && length < 4)
        {
            length++;
        }

        if (length > 0 && Current is not '$' and not '@')
        {
            return 0;
        }

        return Peek(length) == '"' ? length + 1 : 0;
    }

    private void SkipString(int prefixAndQuote)
    {
        var prefix = _source.AsSpan(_position, prefixAndQuote - 1);
        var interpolated = prefix.Contains('$');
        var verbatim = prefix.Contains('@');
        _position += prefixAndQuote - 1;
        var quotes = CountRun('"');
        if (quotes >= 3)
        {
            SkipRawString(quotes);
            return;
        }

        _position++;
        SkipQuotedBody(interpolated, verbatim);
    }

    private void SkipQuotedBody(bool interpolated, bool verbatim)
    {
        while (_position < _source.Length)
        {
            if (Current == '"' && verbatim && Peek() == '"')
            {
                _position += 2;
            }
            else if (Current == '"' || (Current == '\n' && !verbatim))
            {
                Advance();
                return;
            }
            else if (Current == '\\' && !verbatim)
            {
                _position += 2;
            }
            else if (interpolated && Current == '{')
            {
                SkipInterpolationHole();
            }
            else
            {
                Advance();
            }
        }
    }

    private void SkipInterpolationHole()
    {
        if (Peek() == '{')
        {
            _position += 2;
            return;
        }

        Advance();
        ScanCode(stopAtClosingBrace: true);
        Advance();
    }

    private void SkipRawString(int quotes)
    {
        _position += quotes;
        var closing = new string('"', quotes);
        var end = _source.IndexOf(closing, _position, StringComparison.Ordinal);
        var stop = end < 0 ? _source.Length : end + quotes;
        while (_position < stop)
        {
            Advance();
        }
    }

    private int CountRun(char character)
    {
        var count = 0;
        while (Peek(count) == character)
        {
            count++;
        }

        return count;
    }

    private void Advance()
    {
        if (_position < _source.Length && Current == '\n')
        {
            _line++;
        }

        _position++;
    }
}
