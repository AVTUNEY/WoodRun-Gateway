using WoodRun.Router.Atc.Ast;

namespace WoodRun.Router.Atc.Parsing;

internal sealed class AstBuilder(string source)
{
    private const int AndPrecedence = 1;
    private const int OrPrecedence = 2;

    private string? _error;

    public AtcParseResult Build(ParseNode expression)
    {
        var result = Expression(expression);
        return _error is null ? AtcParseResult.Ok(result!) : AtcParseResult.Fail(_error);
    }

    private AtcExpression? Expression(ParseNode node)
    {
        var index = 0;
        return Climb(node.Children, ref index, 0);
    }

    private AtcExpression? Climb(List<ParseNode> items, ref int index, int minimumPrecedence)
    {
        var left = Term(items[index++]);
        while (index < items.Count)
        {
            var precedence = items[index].Rule == AtcRule.and_op ? AndPrecedence : OrPrecedence;
            if (precedence <= minimumPrecedence)
            {
                return left;
            }

            var isAnd = items[index++].Rule == AtcRule.and_op;
            var right = Climb(items, ref index, precedence);
            left = left is null || right is null ? null : isAnd ? new AtcAnd(left, right) : new AtcOr(left, right);
        }

        return left;
    }

    private AtcExpression? Term(ParseNode term)
    {
        var inner = term.First;
        if (inner.Rule == AtcRule.predicate)
        {
            return new PredicateBuilder(source, Fail).Build(inner);
        }

        var negated = inner.First.Rule == AtcRule.not_op;
        var expression = Expression(negated ? inner.Children[1] : inner.First);
        return negated && expression is not null ? new AtcNot(expression) : expression;
    }

    private void Fail(ParseNode node, string message) =>
        _error ??= PestErrorText.AtSpan(source, node.Start, node.End, message);
}
