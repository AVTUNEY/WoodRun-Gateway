namespace WoodRun.Schema;

public sealed record SchemaBuildResult(EntitySchema? Schema, string? Error)
{
    public bool IsValid => Schema is not null;

    public static SchemaBuildResult Ok(EntitySchema schema) => new(schema, null);

    public static SchemaBuildResult Fail(string error) => new(null, error);
}
