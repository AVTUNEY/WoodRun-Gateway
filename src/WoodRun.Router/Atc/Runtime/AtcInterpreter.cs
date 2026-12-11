using System.Globalization;
using WoodRun.Router.Atc.Ast;

namespace WoodRun.Router.Atc.Runtime;

public static class AtcInterpreter
{
    public static bool Execute(AtcExpression expression, AtcContext context, AtcMatch match)
    {
        ArgumentNullException.ThrowIfNull(expression);
        return expression switch
        {
            AtcAnd and => Execute(and.Left, context, match) && Execute(and.Right, context, match),
            AtcOr or => Execute(or.Left, context, match) || Execute(or.Right, context, match),
            AtcNot not => !Execute(not.Inner, context, match),
            AtcPredicate predicate => Evaluate(predicate, context, match),
            _ => false,
        };
    }

    private static bool Evaluate(AtcPredicate predicate, AtcContext context, AtcMatch match)
    {
        var values = context.ValuesOf(predicate.Lhs.Field);
        if (values is null)
        {
            return false;
        }

        var any = predicate.Lhs.Any;
        foreach (var raw in values)
        {
            var value = predicate.Lhs.Lower && raw.Text is { } text ? raw with { Text = RustCase.ToLower(text) } : raw;
            var matched = Test(predicate, value, match);
            if (matched && any)
            {
                return true;
            }

            if (!matched && !any)
            {
                return false;
            }
        }

        return !any && values.Count > 0;
    }

    private static bool Test(AtcPredicate predicate, AtcValue value, AtcMatch match)
    {
        var rhs = predicate.Rhs;
        return predicate.Operator switch
        {
            AtcOperator.Equals => Record(Same(value, rhs), predicate, rhs.Text, match),
            AtcOperator.NotEquals => !Same(value, rhs),
            AtcOperator.Regex => MatchRegex(predicate, value.Text!, match),
            AtcOperator.Prefix => Record(value.Text!.StartsWith(rhs.Text, StringComparison.Ordinal), predicate, rhs.Text, match),
            AtcOperator.Postfix => Record(value.Text!.EndsWith(rhs.Text, StringComparison.Ordinal), predicate, rhs.Text, match),
            AtcOperator.Greater => value.Number > rhs.Number,
            AtcOperator.GreaterOrEqual => value.Number >= rhs.Number,
            AtcOperator.Less => value.Number < rhs.Number,
            AtcOperator.LessOrEqual => value.Number <= rhs.Number,
            AtcOperator.In => InNetwork(value, rhs),
            AtcOperator.NotIn => !InNetwork(value, rhs),
            AtcOperator.Contains => value.Text!.Contains(rhs.Text, StringComparison.Ordinal),
            _ => false,
        };
    }

    private static bool InNetwork(AtcValue value, AtcLiteral rhs) =>
        value.Address!.AddressFamily == rhs.Network.BaseAddress.AddressFamily && rhs.Network.Contains(value.Address);

    private static bool Same(AtcValue value, AtcLiteral rhs) => (value.Type, rhs.Type) switch
    {
        (AtcType.Text, AtcType.Text) => string.Equals(value.Text, rhs.Text, StringComparison.Ordinal),
        (AtcType.Number, AtcType.Number) => value.Number == rhs.Number,
        (AtcType.IpAddr, AtcType.IpAddr) => value.Address!.Equals(rhs.Address),
        _ => false,
    };

    private static bool Record(bool matched, AtcPredicate predicate, string value, AtcMatch match)
    {
        if (matched)
        {
            match.Matches[predicate.Lhs.Field] = value;
        }

        return matched;
    }

    private static bool MatchRegex(AtcPredicate predicate, string subject, AtcMatch match)
    {
        if (predicate.Rhs.Regex!.Match(subject) is not { } found)
        {
            return false;
        }

        match.Matches[predicate.Lhs.Field] = found.Value;
        for (var number = 0; number < found.Groups.Count; number++)
        {
            if (found.Groups[number] is { } group)
            {
                match.Captures[number.ToString(CultureInfo.InvariantCulture)] = group;
            }
        }

        foreach (var (name, number) in found.Names)
        {
            if (found.Groups[number] is { } named)
            {
                match.Captures[name] = named;
            }
        }

        return true;
    }
}
