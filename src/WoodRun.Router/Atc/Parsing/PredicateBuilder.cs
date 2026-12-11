using WoodRun.Core.Patterns;
using WoodRun.Router.Atc.Ast;
using WoodRun.Router.Atc.Parsing.Literals;

namespace WoodRun.Router.Atc.Parsing;

internal sealed class PredicateBuilder(string source, Action<ParseNode, string> fail)
{
    private const string RegexNeedsString = "regex operator can only be used with String operands";
    private const string LowerFunction = "lower";
    private const string AnyFunction = "any";

    public AtcPredicate? Build(ParseNode predicate)
    {
        var lhs = Lhs(predicate.Children[0]);
        if (lhs is null)
        {
            return null;
        }

        var op = Operator(predicate.Children[1]);
        if (op is null)
        {
            fail(predicate.Children[1], "unsupported binary operator: " + predicate.Children[1].Text(source));
            return null;
        }

        var rhsNode = predicate.Children[2];
        var rhs = Rhs(rhsNode.First);
        if (rhs is null)
        {
            return null;
        }

        if (op != AtcOperator.Regex)
        {
            return new AtcPredicate(lhs, op.Value, rhs);
        }

        var regex = rhs.Type == AtcType.Text ? Regex(rhsNode, rhs.Text) : FailWith(rhsNode, RegexNeedsString);
        return regex is null ? null : new AtcPredicate(lhs, op.Value, regex);
    }

    private AtcLhs? Lhs(ParseNode node)
    {
        var inner = node.First;
        if (inner.Rule == AtcRule.ident)
        {
            return new AtcLhs(inner.Text(source), false, false);
        }

        var name = inner.Children[0].Text(source);
        var nested = Lhs(inner.Children[1]);
        return name switch
        {
            _ when nested is null => null,
            LowerFunction => nested with { Lower = true },
            AnyFunction => nested with { Any = true },
            _ => FailWith<AtcLhs>(inner, "unknown transformation function: " + name),
        };
    }

    private AtcOperator? Operator(ParseNode node) => node.Text(source) switch
    {
        "==" => AtcOperator.Equals,
        "!=" => AtcOperator.NotEquals,
        "~" => AtcOperator.Regex,
        "^=" => AtcOperator.Prefix,
        "=^" => AtcOperator.Postfix,
        ">=" => AtcOperator.GreaterOrEqual,
        ">" => AtcOperator.Greater,
        "<=" => AtcOperator.LessOrEqual,
        "<" => AtcOperator.Less,
        "in" => AtcOperator.In,
        "not in" => AtcOperator.NotIn,
        "contains" => AtcOperator.Contains,
        _ => null,
    };

    private AtcLiteral? Rhs(ParseNode node)
    {
        var text = node.Text(source);
        return node.Rule switch
        {
            AtcRule.str_literal => AtcLiteral.FromString(StringValue(node)),
            AtcRule.rawstr_literal => AtcLiteral.FromString(text[3..^2]),
            AtcRule.int_literal => Int(node),
            AtcRule.ipv4_literal => Address(node, RustAddresses.ParseIpv4(text)),
            AtcRule.ipv6_literal => Address(node, RustAddresses.ParseIpv6(text)),
            AtcRule.ipv4_cidr_literal => Network(node, RustNetworks.Parse(text, ipv6: false)),
            _ => Network(node, RustNetworks.Parse(text, ipv6: true)),
        };
    }

    private string StringValue(ParseNode node) => string.Concat(node.Children.Select(child => child.Rule == AtcRule.str_esc
        ? child.Text(source)[1] switch
        {
            'n' => "\n",
            'r' => "\r",
            't' => "\t",
            var other => other.ToString(),
        }
        : child.Text(source)));

    private AtcLiteral? Int(ParseNode node)
    {
        var digits = node.First;
        var radix = digits.Rule switch
        {
            AtcRule.hex_digits => 16,
            AtcRule.oct_digits => 8,
            _ => 10,
        };
        var parsed = RustIntegers.Parse(digits.Text(source), radix);
        if (parsed.Error is not null)
        {
            return FailWith(digits, parsed.Error);
        }

        return AtcLiteral.FromInt(node.Text(source).StartsWith('-') ? -parsed.Value : parsed.Value);
    }

    private AtcLiteral? Address(ParseNode node, LiteralResult<System.Net.IPAddress> parsed) =>
        parsed.Value is { } address ? AtcLiteral.FromAddress(address) : FailWith(node, parsed.Error!);

    private AtcLiteral? Network(ParseNode node, LiteralResult<System.Net.IPNetwork> parsed) =>
        parsed.Error is null ? AtcLiteral.FromNetwork(parsed.Value) : FailWith(node, parsed.Error);

    private AtcLiteral? Regex(ParseNode node, string pattern)
    {
        var compiled = CompatRegex.Create(pattern, RegexDialect.Rust);
        return compiled.Regex is { } regex
            ? AtcLiteral.FromRegex(pattern, regex)
            : FailWith(node, RustRegexErrorText.Format(pattern, compiled.Error!));
    }

    private AtcLiteral? FailWith(ParseNode node, string message) => FailWith<AtcLiteral>(node, message);

    private T? FailWith<T>(ParseNode node, string message)
        where T : class
    {
        fail(node, message);
        return null;
    }
}
