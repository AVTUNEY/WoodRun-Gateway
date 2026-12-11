using System.Text;

namespace WoodRun.Pdk.Templates;

internal sealed class LuaTemplate
{
    private readonly IReadOnlyList<(string Literal, TemplateNode? Expression)> _pieces;

    private LuaTemplate(IReadOnlyList<(string, TemplateNode?)> pieces) => _pieces = pieces;

    public bool IsConstant => _pieces.All(static piece => piece.Expression is null);

    public static LuaTemplate Compile(string source)
    {
        var pieces = new List<(string, TemplateNode?)>();
        var start = 0;
        var position = 0;
        while ((position = source.IndexOf("$(", position, StringComparison.Ordinal)) >= 0)
        {
            var end = ClosingParen(source, position + 1);
            if (end < 0)
            {
                break;
            }

            pieces.Add((source[start..position], TemplateParser.Parse(source[(position + 2)..end])));
            start = position = end + 1;
        }

        pieces.Add((source[start..], null));
        return new LuaTemplate(pieces);
    }

    public string Render(TemplateEnvironment environment)
    {
        var output = new StringBuilder();
        foreach (var (literal, expression) in _pieces)
        {
            output.Append(literal);
            if (expression?.Evaluate(environment) is { } value && LuaValues.IsTruthy(value))
            {
                output.Append(LuaValues.ToText(value));
            }
        }

        return output.ToString();
    }

    private static int ClosingParen(string source, int open)
    {
        var depth = 0;
        for (var index = open; index < source.Length; index++)
        {
            depth += source[index] switch { '(' => 1, ')' => -1, _ => 0 };
            if (depth == 0)
            {
                return index;
            }
        }

        return -1;
    }
}
