namespace WoodRun.Router.Atc.Ast;

public sealed class AtcNot(AtcExpression inner) : AtcExpression
{
    public AtcExpression Inner { get; } = inner;
}
