using System.Runtime.CompilerServices;
using WoodRun.Schema.Definitions;

namespace WoodRun.Schema;

public sealed class SchemaRegistry(SchemaEnvironment? environment = null)
{
    private const string WorkspacesName = "workspaces";

    private readonly Dictionary<string, EntitySchema> _schemas = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Dictionary<string, SchemaConstraint>> _constraints = new(StringComparer.Ordinal);
    private readonly Dictionary<string, SchemaConstraint> _workspaceable = new(StringComparer.Ordinal);
    private readonly List<SchemaConstraint> _mergedWorkspaceConstraints = [];
    private readonly Dictionary<string, JsonSchemaValidator> _jsonSchemas = new(StringComparer.Ordinal);
    private readonly ConditionalWeakTable<FieldDefinition, EntitySchema> _recordSchemas = [];

    public SchemaEnvironment Environment { get; } = environment ?? SchemaEnvironment.Default;

    public IReadOnlyList<string> PluginEntityNames { get; internal set; } = [];

    public EntitySchema? Get(string name) => _schemas.GetValueOrDefault(name);

    public void AddJsonSchema(string name, JsonSchemaValidator validator) => _jsonSchemas[name] = validator;

    public void RemoveJsonSchema(string name) => _jsonSchemas.Remove(name);

    public JsonSchemaValidator? GetJsonSchema(string name) => _jsonSchemas.GetValueOrDefault(name);

    public IReadOnlyList<SchemaConstraint> GetConstraints(EntitySchema schema)
    {
        if (schema.Name == WorkspacesName)
        {
            return WorkspaceConstraints();
        }

        return schema.Name is not null && _constraints.TryGetValue(schema.Name, out var constraints)
            ? [.. constraints.Values]
            : [];
    }

    internal void Register(EntitySchema schema)
    {
        _constraints.TryAdd(schema.Name!, new Dictionary<string, SchemaConstraint>(StringComparer.Ordinal));
        _schemas[schema.Name!] = schema;
    }

    internal void AddConstraint(string reference, SchemaConstraint constraint)
    {
        if (_constraints.TryGetValue(reference, out var constraints))
        {
            constraints[constraint.Schema.Name!] = constraint;
        }
    }

    internal void AddWorkspaceable(EntitySchema schema) =>
        _workspaceable.TryAdd(schema.Name!, new SchemaConstraint(schema));

    internal EntitySchema RecordSchema(FieldDefinition field) =>
        field.RecordSchema ?? _recordSchemas.GetValue(field, record => EntitySchema.ForRecord(record, this));

    private List<SchemaConstraint> WorkspaceConstraints()
    {
        if (_constraints.TryGetValue(WorkspacesName, out var explicitConstraints))
        {
            foreach (var constraint in explicitConstraints.Values)
            {
                if (!_mergedWorkspaceConstraints.Contains(constraint))
                {
                    _mergedWorkspaceConstraints.Add(constraint);
                }
            }
        }

        return [.. _workspaceable.Values, .. _mergedWorkspaceConstraints];
    }
}
