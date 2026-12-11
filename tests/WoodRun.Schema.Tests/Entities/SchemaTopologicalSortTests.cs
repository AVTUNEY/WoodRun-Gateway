using WoodRun.Schema.Entities;

namespace WoodRun.Schema.Tests.Entities;

public sealed class SchemaTopologicalSortTests
{
    private readonly SchemaRegistry _registry = new();

    [Fact(DisplayName = "sorts an array of unrelated schemas alphabetically by name")]
    public void Sorts_unrelated_schemas_alphabetically()
    {
        var a = Schema("a");
        var b = Schema("b");
        var c = Schema("c");

        Assert.Equal(["a", "b", "c"], Names(c, a, b));
    }

    [Fact(DisplayName = "it puts destinations first")]
    public void It_puts_destinations_first()
    {
        var a = Schema("a");
        var c = Schema("c", "a");
        var b = Schema("b", "a", "c");

        Assert.Equal(["a", "c", "b"], Names(a, b, c));
    }

    [Fact(DisplayName = "puts core entities first, even when no relations")]
    public void Puts_core_entities_first() => Assert.Equal(["routes", "a"], Names(Schema("a"), Schema("routes")));

    [Fact(DisplayName = "puts workspaces before core and others, when no relations")]
    public void Puts_workspaces_before_core_and_others() =>
        Assert.Equal(["workspaces", "routes", "a"], Names(Schema("a"), Schema("routes"), Schema("workspaces")));

    [Fact(DisplayName = "puts workspaces first, core entities second, and other entities afterwards, even with relations")]
    public void Puts_workspaces_first_core_second_with_relations()
    {
        var a = Schema("a");
        var services = Schema("services");
        var b = SchemaWithFields("b", ("service", "services"), ("a", "a"));
        var routes = SchemaWithFields("routes", ("service", "services"));
        var workspaces = Schema("workspaces");

        Assert.Equal(["workspaces", "services", "routes", "a", "b"], Names(services, b, a, workspaces, routes));
    }

    [Fact(DisplayName = "overrides core order if dependencies force it")]
    public void Overrides_core_order_if_dependencies_force_it()
    {
        var a = Schema("a");
        var services = Schema("services", "a");
        var workspaces = Schema("workspaces", "a");

        Assert.Equal(["a", "workspaces", "services"], Names(services, a, workspaces));
    }

    [Fact(DisplayName = "returns an error if cycles are found")]
    public void Returns_an_error_if_cycles_are_found()
    {
        Schema("b");
        var a = Schema("a", "b");
        var b = Schema("b", "a");

        var (sorted, error) = SchemaTopologicalSort.Sort([a, b]);

        Assert.Null(sorted);
        Assert.Equal("Cycle detected, cannot sort topologically", error);
    }

    private EntitySchema Schema(string name, params string[] references) =>
        SchemaWithFields(name, [.. references.Select(static reference => (reference, reference))]);

    private EntitySchema SchemaWithFields(string name, params (string Field, string Reference)[] foreignKeys) =>
        EntitySchema.Create(new SchemaDefinition { Name = name, Fields = [.. foreignKeys.Select(static key => Foreign(key.Field, key.Reference))] }, _registry);

    private static FieldDefinition Foreign(string name, string reference) => new() { Name = name, Type = FieldType.Foreign, Reference = reference };

    private static IReadOnlyList<string?> Names(params EntitySchema[] schemas)
    {
        var (sorted, error) = SchemaTopologicalSort.Sort(schemas);
        Assert.Null(error);
        return [.. sorted!.Select(static schema => schema.Name)];
    }
}
