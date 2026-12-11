using System.Collections.Immutable;

namespace WoodRun.Configuration;

public sealed record ListValue(ImmutableArray<string> Items) : ConfigurationValue
{
    private const string Separator = ", ";

    public override string ToDisplayString() => string.Join(Separator, Items);

    public bool Equals(ListValue? other) => other is not null && Items.SequenceEqual(other.Items);

    public override int GetHashCode() => Items.Length;
}
