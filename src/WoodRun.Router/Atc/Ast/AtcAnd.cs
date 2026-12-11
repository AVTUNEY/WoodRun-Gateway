namespace WoodRun.Router.Atc.Ast;

public sealed class AtcAnd(AtcExpression left, AtcExpression right) : AtcExpression
{
    public AtcExpression Left { get; } = left;

    public AtcExpression Right { get; } = right;
}
