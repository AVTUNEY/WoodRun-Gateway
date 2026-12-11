using System.Text.Json.Nodes;
using WoodRun.Admin.Entities;
using WoodRun.Admin.Node;
using WoodRun.Admin.Paging;
using WoodRun.Data.Postgres.Strategy;
using WoodRun.Schema.Errors;

namespace WoodRun.Admin.Stores;

internal sealed class SnapshotEntityStore(GatewayNode node) : IEntityStore
{
    private const string Create = "create";
    private const string Upsert = "create or update";
    private const string Update = "update";
    private const string Remove = "remove";
    private const string BadBase64 = "bad base64 encoding";
    private const string UnexpectedRows = "unexpected rows in the configuration";

    public Task<DataResult<JsonObject>> SelectAsync(AdminEntity entity, EntityKey key, CancellationToken cancellationToken)
    {
        var reader = node.Reader();
        var lookup = Lookup(reader, entity, key);
        if (lookup.Error is { } error)
        {
            return Task.FromResult(DataResults.Fail<JsonObject>(error));
        }

        var row = lookup.Row is { } found ? reader.Render(entity, found) : null;
        return Task.FromResult(DataResults.Ok(row));
    }

    public async Task<DataResult<JsonObject>> SelectForDisplayAsync(AdminEntity entity, EntityKey key, CancellationToken cancellationToken)
    {
        var selected = await SelectAsync(entity, key, cancellationToken);
        return entity.Name == EntityCatalog.Certificates && selected is { Error: null, Value: null }
            ? DataResults.Fail<JsonObject>(DaoError.NotFound(ResolvedKey.Of(entity, key).PrimaryKey ?? []))
            : selected;
    }

    public Task<DataResult<JsonObject>> SelectByFieldAsync(AdminEntity entity, string field, string value, CancellationToken cancellationToken)
    {
        if (EntityLookup.ValidateUnique(entity, field, value) is { } error)
        {
            return Task.FromResult(DataResults.Fail<JsonObject>(error));
        }

        var reader = node.Reader();
        var row = reader.FindByField(entity, field, value) is { } found ? reader.Render(entity, found) : null;
        return Task.FromResult(DataResults.Ok(row));
    }

    public Task<DataResult<JsonObject>> SelectByCacheKeyAsync(AdminEntity entity, JsonObject values, CancellationToken cancellationToken)
    {
        var reader = node.Reader();
        var match = reader.RowsSortedById(entity).Select(row => reader.Render(entity, row))
            .FirstOrDefault(row => (entity.Schema.Definition.CacheKey ?? []).All(field => SameValue(row[field], values[field])));
        return Task.FromResult(DataResults.Ok(match));
    }

    public Task<DataResult<StorePage>> PageAsync(AdminEntity entity, PageQuery query, PageParent? parent, CancellationToken cancellationToken) =>
        Task.FromResult(Page(entity, query, parent, latestTargets: parent is not null && TargetPager.Applies(parent.Relation)));

    private DataResult<StorePage> Page(AdminEntity entity, PageQuery query, PageParent? parent, bool latestTargets)
    {
        var reader = node.Reader();
        var targets = latestTargets;
        var offset = targets || query.OffsetText is null ? null : OffsetToken.Decode(query.OffsetText);
        if (!targets && query.OffsetText is { } text && offset is null)
        {
            return DataResults.Fail<StorePage>(DaoError.InvalidOffset(text, BadBase64));
        }

        var keyed = query with { Offset = offset };
        var page = parent is null ? CollectionPager.Page(reader, entity, keyed)
            : targets ? TargetPager.Page(reader, parent.Relation, parent.Id, keyed)
            : CollectionPager.PageChildren(reader, parent.Relation, parent.Id, keyed);
        if (page is null)
        {
            return DataResults.Fail<StorePage>(DaoError.DatabaseError(UnexpectedRows));
        }

        var rows = page.Rows.Select(row => reader.Render(entity, row)).ToList();
        return DataResults.Ok(new StorePage(rows, page.Offset));
    }

    public Task<DataResult<StorePage>> PageAllTargetsAsync(PageParent upstream, PageQuery query, CancellationToken cancellationToken) =>
        Task.FromResult(Page(upstream.Relation.Child, query, upstream, latestTargets: false));

    public Task<DataResult<JsonObject>> SelectTargetAsync(PageParent upstream, string target, CancellationToken cancellationToken)
    {
        var reader = node.Reader();
        var relation = upstream.Relation;
        var match = TargetPager.SortedByCreation(reader.ChildrenSortedById(relation.Child, relation.ForeignField, upstream.Id))
            .LastOrDefault(row => TargetPager.TargetOf(row) == target);
        var rendered = match.ValueKind == System.Text.Json.JsonValueKind.Undefined ? null : reader.Render(relation.Child, match);
        return Task.FromResult(DataResults.Ok(rendered));
    }

    public Task<DataResult<StorePage>> PageByTagAsync(string tag, PageQuery query, CancellationToken cancellationToken) =>
        Task.FromResult(DataResults.Ok(new StorePage([], null)));

    public Task<DataResult<JsonObject>> InsertAsync(AdminEntity entity, WriteRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(DataResults.Fail<JsonObject>(Unsupported(entity, Create, null)));

    public Task<DataResult<JsonObject>> UpdateAsync(AdminEntity entity, EntityKey key, WriteRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(DataResults.Fail<JsonObject>(Unsupported(entity, Update, key)));

    public Task<DataResult<JsonObject>> UpsertAsync(AdminEntity entity, EntityKey key, WriteRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(DataResults.Fail<JsonObject>(Unsupported(entity, Upsert, key)));

    public Task<DataResult<bool>> DeleteAsync(AdminEntity entity, EntityKey key, CancellationToken cancellationToken)
    {
        var lookup = Lookup(node.Reader(), entity, key);
        var result = lookup.Error is { } error ? DataResults.Fail<bool>(error)
            : lookup.Row is null ? DataResults.Ok(false)
            : DataResults.Fail<bool>(Unsupported(entity, Remove, key));
        return Task.FromResult(result);
    }

    private static LookupResult Lookup(EntityReader reader, AdminEntity entity, EntityKey key)
    {
        if (key.Text is { } text)
        {
            return EntityLookup.Select(reader, entity, text);
        }

        var id = key.PrimaryKey?[AdminEntity.IdField] is JsonValue value && value.TryGetValue<string>(out var idText) ? idText : "";
        return EntityLookup.IsValidUuid(id)
            ? new LookupResult(reader.FindById(entity, id), null)
            : new LookupResult(null, EntityLookup.InvalidPrimaryKey(entity, id));
    }

    private static bool SameValue(JsonNode? stored, JsonNode? wanted) =>
        (stored is JsonObject reference ? reference[AdminEntity.IdField] : stored)?.ToJsonString() == (wanted is JsonObject key ? key[AdminEntity.IdField] : wanted)?.ToJsonString();

    private static DaoError Unsupported(AdminEntity entity, string operation, EntityKey? key)
    {
        var message = key is not null && ResolvedKey.Of(entity, key) is { IsEndpointKey: true, Field: { } field }
            ? $"cannot {operation} '{entity.Name}' entities by '{field}' when not using a database"
            : $"cannot {operation} '{entity.Name}' entities when not using a database";
        return DaoError.OperationUnsupported(message);
    }
}
