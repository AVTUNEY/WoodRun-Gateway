using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Observability;

internal static class SchemaLiterals
{
    public static IReadOnlyList<Literal> From(IReadOnlyList<string> values) => [.. values.Select(static value => (Literal)value)];
}
