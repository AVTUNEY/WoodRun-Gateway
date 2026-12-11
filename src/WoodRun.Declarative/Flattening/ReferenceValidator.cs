using System.Text.Json.Nodes;
using WoodRun.Core.Lua;
using WoodRun.Declarative.Lua;
using WoodRun.Declarative.Schema;
using WoodRun.Schema.Errors;

namespace WoodRun.Declarative.Flattening;

internal sealed class ReferenceValidator(DeclarativeSchema schema)
{
    private const string IdField = "id";
    private const string PrimaryKeyName = "primary key";

    private readonly ReferenceIndex _index = new();
    private readonly SortedDictionary<string, SortedDictionary<string, List<ExpectedReference>>> _expected = new(StringComparer.Ordinal);
    private readonly ErrorTree _errors = new();

    public static (ReferenceIndex? Index, ErrorTree? Errors) Validate(DeclarativeSchema schema, JsonObject input)
    {
        var validator = new ReferenceValidator(schema);
        validator.Populate(input, null, 0);
        validator.CheckExpected();
        return validator._errors.IsEmpty ? (validator._index, null) : (null, validator._errors);
    }

    public static string UniquenessMessage(string entity, string key, string value) =>
        $"uniqueness violation: '{entity}' entity with {key} set to '{value}' already declared";

    private void Populate(JsonObject input, string? parentEntity, int parentIndex)
    {
        foreach (var list in EntityLists.Of(schema, input, parentEntity))
        {
            var entitySchema = schema.Entity(list.Entity);
            var endpointKey = entitySchema.Definition.EndpointKey;
            var useKey = endpointKey is not null && entitySchema.FieldsByName.GetValueOrDefault(endpointKey)?.Unique == true;
            for (var position = 0; position < list.Items.Count; position++)
            {
                if (list.Items[position] is not JsonObject item)
                {
                    continue;
                }

                var location = new ErrorLocation(parentEntity, parentIndex, list.Entity, position + 1);
                Populate(item, list.Entity, position + 1);
                var key = useKey ? LuaText.AsString(item[endpointKey!]) : null;
                var itemId = PrimaryKeys.ToKeyString(entitySchema, item);
                var failed = key is not null && !_index.AddKey(entitySchema, item, list.Entity, key);
                if (failed)
                {
                    AddError(location, UniquenessMessage(list.Entity, endpointKey!, key!));
                }

                RecordId(list.Entity, itemId, item, failed, location);
                RecordReferences(list.Entity, item, key ?? itemId);
                if (list.ParentKey is not null && list.ChildKey is not null)
                {
                    item[list.ChildKey] = list.ParentKey.DeepClone();
                }
            }
        }
    }

    private void RecordId(string entity, string itemId, JsonObject item, bool failed, ErrorLocation location)
    {
        var ids = _index.Ids(entity);
        if (!failed && ids.Contains(itemId))
        {
            AddError(location, UniquenessMessage(entity, PrimaryKeyName, itemId));
            return;
        }

        ids.Add(itemId, item);
    }

    private void RecordReferences(string entity, JsonObject item, string at)
    {
        var references = schema.Relations.ReferencesOf(entity);
        foreach (var (field, value) in item)
        {
            if (value is not null && references.TryGetValue(field, out var referenced))
            {
                var expected = Ensure(Ensure(_expected, entity), referenced);
                expected.Add(new ExpectedReference(ReferenceIndex.WorkspaceOf(item), field, value.DeepClone(), at));
            }
        }
    }

    private void CheckExpected()
    {
        foreach (var (entity, byReference) in _expected)
        {
            foreach (var (referenced, references) in byReference)
            {
                foreach (var reference in references.Where(reference => !Exists(reference, referenced)))
                {
                    var display = LuaText.AsString(reference.Value) ?? CjsonText.Encode(reference.Value);
                    var message = $"invalid reference '{reference.Field}: {display}' (no such entry in '{referenced}')";
                    EnsureTree(EnsureTree(_errors, entity), reference.At).Append(message);
                }
            }
        }
    }

    private bool Exists(ExpectedReference reference, string referenced)
    {
        var key = LuaText.AsString(reference.Value) ?? LuaText.AsString((reference.Value as JsonObject)?[IdField]);
        return key is not null && _index.Find(reference.Workspace, key, referenced) is not null;
    }

    private void AddError(ErrorLocation location, string message)
    {
        var parent = location.ParentEntity is null
            ? _errors
            : EnsureTree(EnsureTree(EnsureTree(_errors, location.ParentEntity), location.ParentIndex), location.Entity);
        var target = location.ParentEntity is null ? EnsureTree(parent, location.Entity) : parent;
        target.Set(location.Index, message);
    }

    private static ErrorTree EnsureTree(ErrorTree tree, ErrorKey key)
    {
        if (tree.GetTree(key) is { } existing)
        {
            return existing;
        }

        var created = new ErrorTree();
        tree.Set(key, created);
        return created;
    }

    private static SortedDictionary<string, List<ExpectedReference>> Ensure(SortedDictionary<string, SortedDictionary<string, List<ExpectedReference>>> map, string key)
    {
        if (!map.TryGetValue(key, out var value))
        {
            value = new SortedDictionary<string, List<ExpectedReference>>(StringComparer.Ordinal);
            map[key] = value;
        }

        return value;
    }

    private static List<ExpectedReference> Ensure(SortedDictionary<string, List<ExpectedReference>> map, string key)
    {
        if (!map.TryGetValue(key, out var value))
        {
            value = [];
            map[key] = value;
        }

        return value;
    }
}
