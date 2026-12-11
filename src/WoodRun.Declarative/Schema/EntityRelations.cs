using WoodRun.Schema;
using WoodRun.Schema.Definitions;

namespace WoodRun.Declarative.Schema;

internal sealed class EntityRelations
{
    private static readonly IReadOnlyDictionary<string, string> _none = new Dictionary<string, string>(StringComparer.Ordinal);

    private readonly Dictionary<string, Dictionary<string, string>> _references = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Dictionary<string, string>> _children = new(StringComparer.Ordinal);

    public EntityRelations(IReadOnlyList<string> knownEntities, Func<string, EntitySchema> schemaOf)
    {
        for (var index = knownEntities.Count - 1; index >= 0; index--)
        {
            var entity = knownEntities[index];
            foreach (var field in ForeignFields(schemaOf(entity)))
            {
                Ensure(_references, entity)[field.Name] = field.Reference!;
                Ensure(_children, field.Reference!)[entity] = field.Name;
            }
        }
    }

    public static IEnumerable<FieldDefinition> ForeignFields(EntitySchema schema) =>
        schema.Fields.Where(static field => field.Type == FieldType.Foreign && field.Reference is not null);

    public IReadOnlyDictionary<string, string> ReferencesOf(string entity) =>
        _references.TryGetValue(entity, out var references) ? references : _none;

    public string? ChildKey(string parent, string child) =>
        _children.TryGetValue(parent, out var children) ? children.GetValueOrDefault(child) : null;

    private static Dictionary<string, string> Ensure(Dictionary<string, Dictionary<string, string>> map, string key)
    {
        if (!map.TryGetValue(key, out var inner))
        {
            inner = new Dictionary<string, string>(StringComparer.Ordinal);
            map[key] = inner;
        }

        return inner;
    }
}
