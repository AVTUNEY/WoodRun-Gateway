using System.Text.Json.Nodes;
using WoodRun.Admin.Entities;
using WoodRun.Admin.Paging;
using WoodRun.Data.Postgres.Dao;
using WoodRun.Data.Postgres.Entities;
using WoodRun.Data.Postgres.Strategy;

namespace WoodRun.Admin.Stores;

internal sealed class PostgresEntityStore(DaoRegistry daos) : IEntityStore
{
    private const string AnyTag = "or";
    private const string AllTags = "and";

    private static readonly DaoOptions _options = new() { Nulls = true };

    public Task<DataResult<JsonObject>> SelectAsync(AdminEntity entity, EntityKey key, CancellationToken cancellationToken)
    {
        var dao = daos[entity.Name];
        var resolved = ResolvedKey.Of(entity, key);
        return resolved.IsEndpointKey
            ? dao.SelectByFieldAsync(resolved.Field!, resolved.Value!, _options, cancellationToken)
            : dao.SelectAsync(resolved.PrimaryKey!, _options, cancellationToken);
    }

    public Task<DataResult<JsonObject>> SelectByFieldAsync(AdminEntity entity, string field, string value, CancellationToken cancellationToken) =>
        daos[entity.Name].SelectByFieldAsync(field, value, _options, cancellationToken);

    public Task<DataResult<JsonObject>> SelectByCacheKeyAsync(AdminEntity entity, JsonObject values, CancellationToken cancellationToken)
    {
        var dao = daos[entity.Name];
        return dao.SelectByCacheKeyAsync(dao.CacheKey(values), _options, cancellationToken);
    }

    public Task<DataResult<StorePage>> PageAsync(AdminEntity entity, PageQuery query, PageParent? parent, CancellationToken cancellationToken)
    {
        var options = query.Tags is { } tags
            ? _options with { Tags = tags.Tags, TagsCondition = tags.MatchAll ? AllTags : AnyTag }
            : _options;
        var foreignKey = parent is null ? null : new JsonObject { [AdminEntity.IdField] = parent.Id };
        if (parent is not null && TargetPager.Applies(parent.Relation))
        {
            return ToStorePageAsync(Targets.PageForUpstreamAsync(foreignKey!, query.Size, query.OffsetText, options, cancellationToken));
        }

        return ToStorePageAsync(daos[entity.Name].PageAsync(query.Size, query.OffsetText, options, cancellationToken, parent?.Relation.ForeignField, foreignKey));
    }

    public Task<DataResult<StorePage>> PageAllTargetsAsync(PageParent upstream, PageQuery query, CancellationToken cancellationToken) =>
        ToStorePageAsync(Targets.PageForUpstreamRawAsync(UpstreamKey(upstream), query.Size, query.OffsetText, _options, cancellationToken));

    public Task<DataResult<JsonObject>> SelectTargetAsync(PageParent upstream, string target, CancellationToken cancellationToken) =>
        Targets.SelectByUpstreamFilterAsync(UpstreamKey(upstream), null, target, _options, cancellationToken);

    public Task<DataResult<StorePage>> PageByTagAsync(string tag, PageQuery query, CancellationToken cancellationToken) =>
        ToStorePageAsync(daos.Get<TagDao>(TagDao.EntityName).PageByTagAsync(tag, query.Size, query.OffsetText, _options, cancellationToken));

    public Task<DataResult<JsonObject>> SelectForDisplayAsync(AdminEntity entity, EntityKey key, CancellationToken cancellationToken)
    {
        if (entity.Name != CertificateDao.EntityName)
        {
            return SelectAsync(entity, key, cancellationToken);
        }

        var primaryKey = ResolvedKey.Of(entity, key).PrimaryKey ?? [];
        return daos.Get<CertificateDao>(CertificateDao.EntityName).SelectWithNameListAsync(primaryKey, _options, cancellationToken);
    }

    public Task<DataResult<JsonObject>> InsertAsync(AdminEntity entity, WriteRequest request, CancellationToken cancellationToken) =>
        daos[entity.Name].InsertAsync(request.Values, Options(request), cancellationToken);

    public Task<DataResult<JsonObject>> UpdateAsync(AdminEntity entity, EntityKey key, WriteRequest request, CancellationToken cancellationToken)
    {
        var dao = daos[entity.Name];
        var resolved = ResolvedKey.Of(entity, key);
        return resolved.IsEndpointKey
            ? dao.UpdateByFieldAsync(resolved.Field!, resolved.Value!, request.Values, Options(request), cancellationToken)
            : dao.UpdateAsync(resolved.PrimaryKey!, request.Values, Options(request), cancellationToken);
    }

    public Task<DataResult<JsonObject>> UpsertAsync(AdminEntity entity, EntityKey key, WriteRequest request, CancellationToken cancellationToken)
    {
        var dao = daos[entity.Name];
        var resolved = ResolvedKey.Of(entity, key);
        return resolved.IsEndpointKey
            ? dao.UpsertByFieldAsync(resolved.Field!, resolved.Value!, request.Values, Options(request), cancellationToken)
            : dao.UpsertAsync(resolved.PrimaryKey!, request.Values, Options(request), cancellationToken);
    }

    public Task<DataResult<bool>> DeleteAsync(AdminEntity entity, EntityKey key, CancellationToken cancellationToken)
    {
        var dao = daos[entity.Name];
        var resolved = ResolvedKey.Of(entity, key);
        return resolved.IsEndpointKey
            ? dao.DeleteByFieldAsync(resolved.Field!, resolved.Value!, _options, cancellationToken)
            : dao.DeleteAsync(resolved.PrimaryKey!, _options, cancellationToken);
    }

    private TargetDao Targets => daos.Get<TargetDao>(TargetDao.EntityName);

    private static JsonObject UpstreamKey(PageParent upstream) => new() { [AdminEntity.IdField] = upstream.Id };

    private static DaoOptions Options(WriteRequest request) => _options with { Ttl = request.Ttl };

    private static async Task<DataResult<StorePage>> ToStorePageAsync(Task<DataResult<DaoPage>> pending)
    {
        var page = await pending;
        return page.Error is { } error
            ? DataResults.Fail<StorePage>(error)
            : DataResults.Ok(new StorePage(page.Value!.Entities, page.Value.Offset));
    }
}
