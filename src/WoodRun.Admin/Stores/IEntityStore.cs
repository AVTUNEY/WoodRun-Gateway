using System.Text.Json.Nodes;
using WoodRun.Admin.Entities;
using WoodRun.Admin.Paging;
using WoodRun.Data.Postgres.Strategy;

namespace WoodRun.Admin.Stores;

internal interface IEntityStore
{
    Task<DataResult<JsonObject>> SelectAsync(AdminEntity entity, EntityKey key, CancellationToken cancellationToken);

    Task<DataResult<JsonObject>> SelectForDisplayAsync(AdminEntity entity, EntityKey key, CancellationToken cancellationToken);

    Task<DataResult<JsonObject>> SelectByFieldAsync(AdminEntity entity, string field, string value, CancellationToken cancellationToken);

    Task<DataResult<JsonObject>> SelectByCacheKeyAsync(AdminEntity entity, JsonObject values, CancellationToken cancellationToken);

    Task<DataResult<StorePage>> PageAsync(AdminEntity entity, PageQuery query, PageParent? parent, CancellationToken cancellationToken);

    Task<DataResult<StorePage>> PageAllTargetsAsync(PageParent upstream, PageQuery query, CancellationToken cancellationToken);

    Task<DataResult<JsonObject>> SelectTargetAsync(PageParent upstream, string target, CancellationToken cancellationToken);

    Task<DataResult<StorePage>> PageByTagAsync(string tag, PageQuery query, CancellationToken cancellationToken);

    Task<DataResult<JsonObject>> InsertAsync(AdminEntity entity, WriteRequest request, CancellationToken cancellationToken);

    Task<DataResult<JsonObject>> UpdateAsync(AdminEntity entity, EntityKey key, WriteRequest request, CancellationToken cancellationToken);

    Task<DataResult<JsonObject>> UpsertAsync(AdminEntity entity, EntityKey key, WriteRequest request, CancellationToken cancellationToken);

    Task<DataResult<bool>> DeleteAsync(AdminEntity entity, EntityKey key, CancellationToken cancellationToken);
}
