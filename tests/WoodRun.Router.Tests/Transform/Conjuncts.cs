namespace WoodRun.Router.Tests.Transform;

internal static class Conjuncts
{
    private const string And = " && ";

    public static List<string> Sorted(string expression)
    {
        var terms = new List<string>();
        var depth = 0;
        var start = 0;
        for (var index = 0; index < expression.Length; index++)
        {
            depth += expression[index] switch
            {
                '(' => 1,
                ')' => -1,
                _ => 0,
            };
            if (depth == 0 && string.CompareOrdinal(expression, index, And, 0, And.Length) == 0)
            {
                terms.Add(expression[start..index]);
                start = index + And.Length;
            }
        }

        terms.Add(expression[start..]);
        return [.. terms.Order(StringComparer.Ordinal)];
    }
}
