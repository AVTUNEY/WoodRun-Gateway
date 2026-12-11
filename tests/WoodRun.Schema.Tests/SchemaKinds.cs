namespace WoodRun.Schema.Tests;

internal static class SchemaKinds
{
    public const string Schema = "schema";
    public const string Subschema = "subschema";

    private const string ParentName = "test";
    private const string ParentKey = "name";
    private const string SubschemaName = "subtest";

    public static EntitySchema Create(string kind, SchemaDefinition definition)
    {
        if (kind == Schema)
        {
            return EntitySchema.Create(definition);
        }

        var parent = EntitySchema.Create(new SchemaDefinition
        {
            Name = ParentName,
            SubschemaKey = ParentKey,
            Fields = definition.Fields,
        });
        Assert.Null(parent.NewSubschema(SubschemaName, definition));
        return parent.Subschemas[SubschemaName];
    }
}
