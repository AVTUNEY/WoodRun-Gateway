using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Engine;
using WoodRun.Schema.Errors;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.EntityChecks;

internal sealed class EntityCheckContext(JsonObject projection, ErrorTree errors, IFieldScope scope, ValidationRun run)
{
    public JsonObject Projection { get; } = projection;

    public ErrorTree Errors { get; } = errors;

    public IFieldScope Scope { get; } = scope;

    public ValidationRun Run { get; } = run;

    public FieldValue Get(string name) => FieldPath.Get(Projection, name);

    public bool IsNonEmpty(string name) => LuaValues.IsNonEmpty(Get(name));

    public IReadOnlyList<string> NonEmpty(IEnumerable<string> names) => [.. names.Where(IsNonEmpty)];

    public FieldDefinition Specialize(string fieldName, FieldDefinition overlay) =>
        FieldOverlay.Apply(overlay, Scope.FindField(fieldName));

    public bool Matches(string fieldName, FieldDefinition overlay, FieldValue value) =>
        value.IsPresent && Scope.ValidateField(Specialize(fieldName, overlay), value.Node) is null;
}
