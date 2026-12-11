using WoodRun.Core;
using WoodRun.Schema.Entities;

namespace WoodRun.Schema.Tests.Entities;

public sealed class EntityDefinitionsTests
{
    public static TheoryData<RouterFlavor> Flavors { get; } =
        [RouterFlavor.Traditional, RouterFlavor.TraditionalCompatible, RouterFlavor.Expressions];

    [Theory(DisplayName = "every registered definition builds")]
    [MemberData(nameof(Flavors))]
    public void Every_registered_definition_builds(RouterFlavor flavor)
    {
        var registry = EntitySchemas.Build(new EntitySchemaOptions { RouterFlavor = flavor });

        foreach (var name in EntitySchemas.CoreEntityNames.Where(static name => name != "filter_chains"))
        {
            Assert.NotNull(registry.Get(name));
        }

        Assert.Equal(8, registry.Get("routes")!.Subschemas.Count);
        Assert.Single(registry.Get("vaults")!.Subschemas);
    }

    [Theory(DisplayName = "defaults satisfy their own validators")]
    [MemberData(nameof(Flavors))]
    public void Defaults_satisfy_their_own_validators(RouterFlavor flavor)
    {
        var registry = EntitySchemas.Build(new EntitySchemaOptions { RouterFlavor = flavor });
        foreach (var (path, field) in AllFields(registry).Where(static entry => entry.Field.Default is { IsNull: false }))
        {
            var single = EntitySchema.Create(new SchemaDefinition { Fields = [field with { Name = "f" }] }, registry);
            var result = single.Validate(new JsonObject { ["f"] = field.Default!.CloneNode() });
            Assert.True(result.IsValid, path + ": " + result.Errors);
        }
    }

    [Theory(DisplayName = "every Lua pattern has a translated regex")]
    [MemberData(nameof(Flavors))]
    public void Every_lua_pattern_has_a_translated_regex(RouterFlavor flavor)
    {
        var registry = EntitySchemas.Build(new EntitySchemaOptions { RouterFlavor = flavor });
        var patterns = AllFields(registry).SelectMany(static entry => Patterns(entry.Field))
            .Concat(Schemas(registry).SelectMany(static schema => schema.Definition.EntityChecks ?? []).OfType<ConditionalCheck>()
                .SelectMany(static check => Patterns(check.IfMatch)))
            .ToList();

        Assert.NotEmpty(patterns);
        Assert.All(patterns, static pattern =>
        {
            Assert.False(string.IsNullOrEmpty(pattern.Source));
            Assert.NotNull(pattern.Regex);
            Assert.True((pattern.Regex.Options & RegexOptions.CultureInvariant) != 0, pattern.Source);
        });
    }

    [Theory(DisplayName = "field names are unique")]
    [MemberData(nameof(Flavors))]
    public void Field_names_are_unique(RouterFlavor flavor)
    {
        var registry = EntitySchemas.Build(new EntitySchemaOptions { RouterFlavor = flavor });
        foreach (var schema in Schemas(registry))
        {
            AssertUnique(schema.Name ?? "", schema.Fields);
        }
    }

    [Theory(DisplayName = "primary keys and foreign references resolve")]
    [MemberData(nameof(Flavors))]
    public void Primary_keys_and_foreign_references_resolve(RouterFlavor flavor)
    {
        var registry = EntitySchemas.Build(new EntitySchemaOptions { RouterFlavor = flavor });
        foreach (var schema in TopLevelSchemas(registry))
        {
            Assert.All(schema.PrimaryKey, key => Assert.Contains(key, schema.FieldsByName.Keys));
            Assert.All(
                schema.Fields.Where(static field => field.Type == FieldType.Foreign),
                field => Assert.NotNull(registry.Get(field.Reference!)));
        }
    }

    private static void AssertUnique(string owner, IReadOnlyList<FieldDefinition> fields)
    {
        var duplicates = fields.GroupBy(static field => field.Name).Where(static group => group.Count() > 1).Select(static group => group.Key);
        Assert.True(!duplicates.Any(), owner + ": " + string.Join(", ", duplicates));
        foreach (var field in fields.Where(static field => field.Fields is not null))
        {
            AssertUnique(owner + "." + field.Name, field.Fields!);
        }
    }

    private static IEnumerable<EntitySchema> TopLevelSchemas(SchemaRegistry registry) =>
        EntitySchemas.CoreEntityNames.Select(registry.Get).OfType<EntitySchema>();

    private static IEnumerable<EntitySchema> Schemas(SchemaRegistry registry) =>
        TopLevelSchemas(registry).SelectMany(static schema => schema.Subschemas.Values.Prepend(schema));

    private static IEnumerable<(string Path, FieldDefinition Field)> AllFields(SchemaRegistry registry) =>
        Schemas(registry).SelectMany(static schema => schema.Fields.SelectMany(field => Flatten(schema.Name + "." + field.Name, field)));

    private static IEnumerable<(string Path, FieldDefinition Field)> Flatten(string path, FieldDefinition field)
    {
        yield return (path, field);
        var children = (field.Fields ?? []).Select(child => (path + "." + child.Name, child))
            .Concat(new[] { field.Elements, field.Keys, field.Values }.OfType<FieldDefinition>().Select(child => (path + "[]", child)));
        foreach (var (childPath, child) in children)
        {
            foreach (var entry in Flatten(childPath, child))
            {
                yield return entry;
            }
        }
    }

    private static IEnumerable<LuaPattern> Patterns(FieldDefinition field) =>
        new[] { field.Match, field.NotMatch }.OfType<LuaPattern>()
            .Concat((field.MatchAll ?? []).Concat(field.MatchNone ?? []).Select(static rule => rule.Pattern))
            .Concat(field.MatchAny?.Patterns ?? [])
            .Concat((field.EntityChecks ?? []).OfType<ConditionalCheck>().SelectMany(static check => Patterns(check.IfMatch)));
}
