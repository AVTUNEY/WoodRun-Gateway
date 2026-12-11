namespace WoodRun.Schema.Definitions;

public sealed record JsonSchemaOptions
{
    public JsonSchemaValidator? Inline { get; init; }

    public string? ParentSubschemaKey { get; init; }

    public string? Namespace { get; init; }

    public bool Optional { get; init; }

    public JsonSchemaValidator? Default { get; init; }
}
