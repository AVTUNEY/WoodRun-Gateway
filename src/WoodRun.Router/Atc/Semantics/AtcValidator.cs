using WoodRun.Router.Atc.Ast;

namespace WoodRun.Router.Atc.Semantics;

public static class AtcValidator
{
    private const string UnknownField = "Unknown LHS field";
    private const string TypeMismatch = "Type mismatch between the LHS and RHS values of predicate";
    private const string LowerNeedsString = "lower-case transformation function only supported with String type fields";
    private const string RegexNeedsString = "Regex operators only supports string operands";
    private const string PrefixNeedsString = "Regex/Prefix/Postfix operators only supports string operands";
    private const string ComparisonNeedsNumber = "Greater/GreaterOrEqual/Lesser/LesserOrEqual operators only supports integer operands";
    private const string InNeedsCidr = "In/NotIn operators only supports IP in CIDR";
    private const string ContainsNeedsString = "Contains operator only supports string operands";

    public static string? Validate(AtcExpression expression, AtcSchema schema)
    {
        ArgumentNullException.ThrowIfNull(expression);
        ArgumentNullException.ThrowIfNull(schema);
        return expression switch
        {
            AtcAnd and => Validate(and.Left, schema) ?? Validate(and.Right, schema),
            AtcOr or => Validate(or.Left, schema) ?? Validate(or.Right, schema),
            AtcNot not => Validate(not.Inner, schema),
            AtcPredicate predicate => ValidatePredicate(predicate, schema),
            _ => throw new ArgumentOutOfRangeException(nameof(expression)),
        };
    }

    public static IReadOnlyList<string> Fields(AtcExpression expression)
    {
        var fields = new List<string>();
        Collect(expression, fields);
        return fields;
    }

    private static string? ValidatePredicate(AtcPredicate predicate, AtcSchema schema)
    {
        if (schema.TypeOf(predicate.Lhs.Field) is not { } lhsType)
        {
            return UnknownField;
        }

        if (predicate.Operator is not (AtcOperator.Regex or AtcOperator.In or AtcOperator.NotIn) && lhsType != predicate.Rhs.Type)
        {
            return TypeMismatch;
        }

        if (predicate.Lhs.Lower && lhsType != AtcType.Text)
        {
            return LowerNeedsString;
        }

        var rhs = predicate.Rhs.Type;
        return predicate.Operator switch
        {
            AtcOperator.Equals or AtcOperator.NotEquals => null,
            AtcOperator.Regex => lhsType == AtcType.Text ? null : RegexNeedsString,
            AtcOperator.Prefix or AtcOperator.Postfix => rhs == AtcType.Text ? null : PrefixNeedsString,
            AtcOperator.In or AtcOperator.NotIn => lhsType == AtcType.IpAddr && rhs == AtcType.IpCidr ? null : InNeedsCidr,
            AtcOperator.Contains => rhs == AtcType.Text ? null : ContainsNeedsString,
            _ => rhs == AtcType.Number ? null : ComparisonNeedsNumber,
        };
    }

    private static void Collect(AtcExpression expression, List<string> fields)
    {
        switch (expression)
        {
            case AtcAnd and:
                Collect(and.Left, fields);
                Collect(and.Right, fields);
                break;
            case AtcOr or:
                Collect(or.Left, fields);
                Collect(or.Right, fields);
                break;
            case AtcNot not:
                Collect(not.Inner, fields);
                break;
            case AtcPredicate predicate when !fields.Contains(predicate.Lhs.Field):
                fields.Add(predicate.Lhs.Field);
                break;
        }
    }
}
