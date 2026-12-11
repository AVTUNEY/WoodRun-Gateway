using System.Text.Json.Nodes;
using WoodRun.Schema.EntityChecks;

namespace WoodRun.Schema.Definitions;

public sealed record SchemaDefinition
{
    public string? Name { get; init; }

    public required IReadOnlyList<FieldDefinition> Fields { get; init; }

    public IReadOnlyList<string> PrimaryKey { get; init; } = [];

    public IReadOnlyList<string>? CacheKey { get; init; }

    public string? EndpointKey { get; init; }

    public string? TableName { get; init; }

    public string? AdminApiName { get; init; }

    public string? AdminApiNestedName { get; init; }

    public bool GenerateAdminApi { get; init; } = true;

    public bool DbExport { get; init; } = true;

    public string? SubschemaKey { get; init; }

    public string? SubschemaError { get; init; }

    public IReadOnlyList<EntityCheck>? EntityChecks { get; init; }

    public Func<JsonObject, CheckResult>? Check { get; init; }

    public IReadOnlyList<ShorthandField>? ShorthandFields { get; init; }

    public IReadOnlyList<Transformation>? Transformations { get; init; }

    public bool Ttl { get; init; }

    public bool Workspaceable { get; init; }
}
