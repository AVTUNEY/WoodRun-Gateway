using WoodRun.Router.Atc.Ast;
using WoodRun.Router.Atc.Parsing;

namespace WoodRun.Router.Atc.Semantics;

public sealed record AtcValidation(AtcExpression? Expression, IReadOnlyList<string> Fields, string? Error)
{
    public bool IsValid => Error is null;

    public static AtcValidation Run(string source, AtcSchema schema)
    {
        var parsed = AtcParser.Parse(source);
        if (parsed.Expression is not { } expression)
        {
            return new AtcValidation(null, [], parsed.Error);
        }

        var error = AtcValidator.Validate(expression, schema);
        return error is null ? new AtcValidation(expression, AtcValidator.Fields(expression), null) : new AtcValidation(null, [], error);
    }
}
