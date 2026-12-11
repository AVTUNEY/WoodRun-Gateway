using WoodRun.Router.Atc.Ast;

namespace WoodRun.Router.Atc.Parsing;

public sealed record AtcParseResult
{
    public AtcExpression? Expression { get; private init; }

    public string? Error { get; private init; }

    public static AtcParseResult Ok(AtcExpression expression) => new() { Expression = expression };

    public static AtcParseResult Fail(string error) => new() { Error = error };
}
