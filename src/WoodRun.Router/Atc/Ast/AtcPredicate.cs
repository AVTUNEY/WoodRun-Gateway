namespace WoodRun.Router.Atc.Ast;

public sealed class AtcPredicate(AtcLhs lhs, AtcOperator op, AtcLiteral rhs) : AtcExpression
{
    public AtcLhs Lhs { get; } = lhs;

    public AtcOperator Operator { get; } = op;

    public AtcLiteral Rhs { get; } = rhs;
}
