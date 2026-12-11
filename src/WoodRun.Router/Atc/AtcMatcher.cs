using WoodRun.Router.Atc.Ast;

namespace WoodRun.Router.Atc;

public sealed record AtcMatcher(ulong Priority, string Id, AtcExpression Expression, IReadOnlyList<string> Fields)
{
    public static int Order(AtcMatcher left, AtcMatcher right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        var byPriority = right.Priority.CompareTo(left.Priority);
        return byPriority != 0 ? byPriority : string.CompareOrdinal(right.Id, left.Id);
    }
}
