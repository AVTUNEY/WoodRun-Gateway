using System.Globalization;
using System.Text;

namespace WoodRun.Pdk.Templates;

internal sealed class TemplateParser(string source)
{
    private int _position;

    public static TemplateNode Parse(string expression)
    {
        var parser = new TemplateParser(expression);
        var node = parser.Or();
        parser.SkipSpace();
        return parser._position == parser.Source.Length ? node : throw parser.Unexpected();
    }

    private string Source { get; } = source;

    private TemplateNode Or()
    {
        var node = And();
        while (Keyword("or"))
        {
            node = new TemplateNode.Or(node, And());
        }

        return node;
    }

    private TemplateNode And()
    {
        var node = Comparison();
        while (Keyword("and"))
        {
            node = new TemplateNode.And(node, Comparison());
        }

        return node;
    }

    private TemplateNode Comparison()
    {
        var node = Concatenation();
        if (Symbol("=="))
        {
            return new TemplateNode.Compare(node, Concatenation(), Negated: false);
        }

        return Symbol("~=") ? new TemplateNode.Compare(node, Concatenation(), Negated: true) : node;
    }

    private TemplateNode Concatenation()
    {
        var node = Unary();
        return Symbol("..") ? new TemplateNode.Concat(node, Concatenation()) : node;
    }

    private TemplateNode Unary() => Keyword("not") ? new TemplateNode.Not(Unary()) : Postfix(Primary());

    private TemplateNode Postfix(TemplateNode node)
    {
        while (true)
        {
            if (Symbol("["))
            {
                node = new TemplateNode.Index(node, Or());
                Expect("]");
            }
            else if (Peek('.') && !PeekText(".."))
            {
                _position++;
                node = new TemplateNode.Index(node, new TemplateNode.Constant(Name() ?? throw Unexpected()));
            }
            else if (Symbol("("))
            {
                node = new TemplateNode.Call(node, Arguments());
            }
            else
            {
                return node;
            }
        }
    }

    private List<TemplateNode> Arguments()
    {
        var arguments = new List<TemplateNode>();
        if (Symbol(")"))
        {
            return arguments;
        }

        do
        {
            arguments.Add(Or());
        }
        while (Symbol(","));
        Expect(")");
        return arguments;
    }

    private TemplateNode Primary()
    {
        SkipSpace();
        if (Symbol("("))
        {
            var inner = Or();
            Expect(")");
            return inner;
        }

        if (_position < Source.Length && Source[_position] is '"' or '\'')
        {
            return new TemplateNode.Constant(StringLiteral());
        }

        if (_position < Source.Length && char.IsAsciiDigit(Source[_position]))
        {
            return new TemplateNode.Constant(NumberLiteral());
        }

        return Name() switch
        {
            null => throw Unexpected(),
            "nil" => new TemplateNode.Constant(null),
            "true" => new TemplateNode.Constant(true),
            "false" => new TemplateNode.Constant(false),
            var name => new TemplateNode.Variable(name),
        };
    }

    private string StringLiteral()
    {
        var quote = Source[_position++];
        var text = new StringBuilder();
        while (_position < Source.Length && Source[_position] != quote)
        {
            var character = Source[_position++];
            if (character == '\\' && _position < Source.Length)
            {
                character = Source[_position++] switch { 'n' => '\n', 't' => '\t', var other => other };
            }

            text.Append(character);
        }

        _position = _position < Source.Length ? _position + 1 : throw new FormatException("unfinished string");
        return text.ToString();
    }

    private double NumberLiteral()
    {
        var start = _position;
        while (_position < Source.Length && (char.IsAsciiDigit(Source[_position]) || Source[_position] == '.'))
        {
            _position++;
        }

        return double.Parse(Source.AsSpan(start, _position - start), CultureInfo.InvariantCulture);
    }

    private string? Name()
    {
        SkipSpace();
        var start = _position;
        while (_position < Source.Length && (char.IsAsciiLetterOrDigit(Source[_position]) || Source[_position] == '_'))
        {
            _position++;
        }

        return _position > start && !char.IsAsciiDigit(Source[start]) ? Source[start.._position] : null;
    }

    private bool Keyword(string keyword)
    {
        SkipSpace();
        var end = _position + keyword.Length;
        if (!PeekText(keyword) || (end < Source.Length && (char.IsAsciiLetterOrDigit(Source[end]) || Source[end] == '_')))
        {
            return false;
        }

        _position = end;
        return true;
    }

    private bool Symbol(string symbol)
    {
        SkipSpace();
        if (!PeekText(symbol))
        {
            return false;
        }

        _position += symbol.Length;
        return true;
    }

    private void Expect(string symbol)
    {
        if (!Symbol(symbol))
        {
            throw Unexpected();
        }
    }

    private bool Peek(char character)
    {
        SkipSpace();
        return _position < Source.Length && Source[_position] == character;
    }

    private bool PeekText(string text) => string.CompareOrdinal(Source, _position, text, 0, text.Length) == 0;

    private void SkipSpace()
    {
        while (_position < Source.Length && char.IsWhiteSpace(Source[_position]))
        {
            _position++;
        }
    }

    private FormatException Unexpected() =>
        new(_position < Source.Length ? $"unexpected symbol near '{Source[_position]}'" : "unexpected end of expression");
}
