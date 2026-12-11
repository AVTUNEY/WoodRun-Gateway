namespace WoodRun.Router.Atc.Parsing;

internal sealed class AtcGrammar(PegState state)
{
    public bool Matcher() => state.Rule(AtcRule.matcher, () => state.Sequence(() =>
        state.Position == 0 && state.Skip() && Expression() && state.Skip() && Eoi()));

    private bool Eoi() => state.Rule(AtcRule.EOI, state.EndOfInput);

    private bool Expression() => state.Rule(AtcRule.expression, () => state.Sequence(() =>
        Term() && state.Skip() && PegState.Optional(() => state.Sequence(() =>
            LogicalTail() && PegState.Repeat(() => state.Sequence(() => state.Skip() && LogicalTail()))))));

    private bool LogicalTail() => state.Sequence(() => LogicalOperator() && state.Skip() && Term());

    private bool LogicalOperator() => AndOperator() || OrOperator();

    private bool AndOperator() => state.Rule(AtcRule.and_op, () => state.Literal("&&"));

    private bool OrOperator() => state.Rule(AtcRule.or_op, () => state.Literal("||"));

    private bool NotOperator() => state.Rule(AtcRule.not_op, () => state.Literal("!"));

    private bool Term() => state.Rule(AtcRule.term, () => Predicate() || ParenthesisedExpression());

    private bool ParenthesisedExpression() => state.Rule(AtcRule.parenthesised_expression, () => state.Sequence(() =>
        PegState.Optional(NotOperator) && state.Skip() && state.Literal("(") && state.Skip() && Expression()
        && state.Skip() && state.Literal(")")));

    private bool Predicate() => state.Rule(AtcRule.predicate, () => state.Sequence(() =>
        Lhs() && state.Skip() && BinaryOperator() && state.Skip() && Rhs()));

    private bool Lhs() => state.Rule(AtcRule.lhs, () => TransformFunction() || Ident());

    private bool TransformFunction() => state.Rule(AtcRule.transform_func, () => state.Sequence(() =>
        Ident() && state.Skip() && state.Literal("(") && state.Skip() && Lhs() && state.Skip() && state.Literal(")")));

    private bool Ident() => state.Rule(AtcRule.ident, () => state.Atomic(Atomicity.Atomic, () => state.Sequence(() =>
        state.Char(char.IsAsciiLetter) && PegState.Repeat(() => state.Char(static c => char.IsAsciiLetterOrDigit(c) || c is '_' or '.')))));

    private bool BinaryOperator() => state.Rule(AtcRule.binary_operator, () =>
        state.Literal("==") || state.Literal("!=") || state.Literal("~") || state.Literal("^=") || state.Literal("=^")
        || state.Literal(">=") || state.Literal(">") || state.Literal("<=") || state.Literal("<") || state.Literal("in")
        || state.Sequence(() => state.Literal("not") && state.Skip() && state.Literal("in")) || state.Literal("contains"));

    private bool Rhs() => state.Rule(AtcRule.rhs, () => StringLiteral() || RawStringLiteral() || IpLiteral() || IntLiteral());

    private bool StringLiteral() => state.Rule(AtcRule.str_literal, () => state.Atomic(Atomicity.CompoundAtomic, () =>
        state.Sequence(() => state.Literal("\"") && PegState.Repeat(() => StringEscape() || StringChar()) && state.Literal("\""))));

    private bool StringChar() => state.Rule(AtcRule.str_char, () => state.Sequence(() =>
        state.Lookahead(false, () => state.Literal("\"") || state.Literal("\\")) && state.AnyCodePoint()));

    private bool StringEscape() => state.Rule(AtcRule.str_esc, () => state.Sequence(() =>
        state.Literal("\\") && (state.Literal("\"") || state.Literal("\\") || state.Literal("n") || state.Literal("r") || state.Literal("t"))));

    private bool RawStringLiteral() => state.Rule(AtcRule.rawstr_literal, () => state.Atomic(Atomicity.CompoundAtomic, () =>
        state.Sequence(() => state.Literal("r#\"") && PegState.Repeat(RawStringChar) && state.Literal("\"#"))));

    private bool RawStringChar() => state.Rule(AtcRule.rawstr_char, () => state.Sequence(() =>
        state.Lookahead(false, () => state.Literal("\"#")) && state.AnyCodePoint()));

    private bool IpLiteral() => Ipv4CidrLiteral() || Ipv6CidrLiteral() || Ipv4Literal() || Ipv6Literal();

    private bool Ipv4Literal() => state.Rule(AtcRule.ipv4_literal, () => state.Atomic(Atomicity.Atomic, () => state.Sequence(() =>
        Digits(1, 3) && state.Between(3, 3, () => state.Sequence(() => state.Literal(".") && Digits(1, 3))))));

    private bool Ipv6Literal() => state.Rule(AtcRule.ipv6_literal, () => state.Atomic(Atomicity.Atomic, () => state.Sequence(() =>
        (state.Literal(":") || HexDigits(1, 4)) && state.Literal(":") && PegState.Repeat(() => HexDigits(1, 4) || state.Literal(":")))));

    private bool Ipv4CidrLiteral() => state.Rule(AtcRule.ipv4_cidr_literal, () => state.Atomic(Atomicity.Atomic, () =>
        state.Sequence(() => Ipv4Literal() && state.Literal("/") && Digits(1, 2))));

    private bool Ipv6CidrLiteral() => state.Rule(AtcRule.ipv6_cidr_literal, () => state.Atomic(Atomicity.Atomic, () =>
        state.Sequence(() => Ipv6Literal() && state.Literal("/") && Digits(1, 3))));

    private bool IntLiteral() => state.Rule(AtcRule.int_literal, () => state.Atomic(Atomicity.CompoundAtomic, () =>
        state.Sequence(() => PegState.Optional(() => state.Literal("-")) && NumberDigits())));

    private bool NumberDigits() => OctalDigits() || state.Sequence(() => state.Literal("0x") && HexDigitsRule()) || DecimalDigits();

    private bool OctalDigits() => state.Rule(AtcRule.oct_digits, () => state.Sequence(() =>
        state.Literal("0") && state.Between(1, int.MaxValue, () => state.Char(static c => c is >= '0' and <= '7'))));

    private bool HexDigitsRule() => state.Rule(AtcRule.hex_digits, () => HexDigits(1, int.MaxValue));

    private bool DecimalDigits() => state.Rule(AtcRule.dec_digits, () => Digits(1, int.MaxValue));

    private bool Digits(int minimum, int maximum) => state.Between(minimum, maximum, () => state.Char(char.IsAsciiDigit));

    private bool HexDigits(int minimum, int maximum) => state.Between(minimum, maximum, () => state.Char(char.IsAsciiHexDigit));
}
