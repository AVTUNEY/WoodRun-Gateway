using System.Text.Json.Nodes;
using WoodRun.Schema.EntityChecks;

namespace WoodRun.Schema.Definitions;

public sealed record FieldDefinition
{
    public string Name { get; init; } = "";

    public FieldType Type { get; init; }

    public string? UnknownTypeName { get; init; }

    public bool Required
    {
        get;
        init
        {
            field = value;
            IsRequiredSpecified = true;
        }
    }

    public bool IsRequiredSpecified { get; private init; }

    public bool Nilable { get; init; }

    public bool Abstract { get; init; }

    public bool Auto { get; init; }

    public bool Unique
    {
        get;
        init
        {
            field = value;
            IsUniqueSpecified = true;
        }
    }

    public bool IsUniqueSpecified { get; private init; }

    public bool Immutable { get; init; }

    public bool Referenceable { get; init; }

    public bool Encrypted { get; init; }

    public bool Transient { get; init; }

    public bool UniqueAcrossWorkspaces { get; init; }

    public Literal? Default { get; init; }

    public Literal? Eq { get; init; }

    public Literal? Ne { get; init; }

    public double? Gt { get; init; }

    public NumberRange? Between { get; init; }

    public int? LenEq { get; init; }

    public int? LenMin { get; init; }

    public int? LenMax { get; init; }

    public LuaPattern? Match { get; init; }

    public LuaPattern? NotMatch { get; init; }

    public IReadOnlyList<PatternRule>? MatchAll { get; init; }

    public IReadOnlyList<PatternRule>? MatchNone { get; init; }

    public AnyPatternRule? MatchAny { get; init; }

    public string? StartsWith { get; init; }

    public IReadOnlyList<Literal>? OneOf { get; init; }

    public IReadOnlyList<Literal>? NotOneOf { get; init; }

    public bool Timestamp { get; init; }

    public bool Uuid { get; init; }

    public bool IsRegex { get; init; }

    public Literal? Contains { get; init; }

    public IReadOnlyList<IReadOnlyList<string>>? MutuallyExclusiveSubsets { get; init; }

    public Func<JsonNode, CheckResult>? CustomValidator { get; init; }

    public string? Err { get; init; }

    public FieldDefinition? Elements { get; init; }

    public FieldDefinition? Keys { get; init; }

    public FieldDefinition? Values { get; init; }

    public IReadOnlyList<FieldDefinition>? Fields { get; init; }

    public EntitySchema? RecordSchema { get; init; }

    public IReadOnlyList<EntityCheck>? EntityChecks { get; init; }

    public IReadOnlyList<ShorthandField>? ShorthandFields { get; init; }

    public string? Reference { get; init; }

    public string? OnDelete { get; init; }

    public JsonSchemaOptions? JsonSchema { get; init; }

    public Deprecation? Deprecation { get; init; }

    public string? Description { get; init; }
}
