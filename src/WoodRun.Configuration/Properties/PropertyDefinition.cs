using System.Collections.Immutable;

namespace WoodRun.Configuration.Properties;

internal sealed record PropertyDefinition(PropertyKind Kind)
{
    public static PropertyDefinition Untyped { get; } = new(PropertyKind.Untyped);

    public ImmutableArray<string> AllowedValues { get; init; } = [];

    public string? AliasOf { get; init; }

    public string? DeprecatedReplacement { get; init; }

    public string? DeprecatedValue { get; init; }

    public bool IsDeprecated { get; init; }

    public ImmutableArray<string> Directives { get; init; } = [];

    public string TypeName => Kind switch
    {
        PropertyKind.Number => "number",
        PropertyKind.Boolean => "boolean",
        PropertyKind.NginxBoolean => "ngx_boolean",
        PropertyKind.Array => "array",
        _ => "string",
    };
}
