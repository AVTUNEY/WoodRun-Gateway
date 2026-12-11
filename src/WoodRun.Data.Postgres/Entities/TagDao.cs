using System.Text.Json.Nodes;
using WoodRun.Data.Postgres.Connection;
using WoodRun.Data.Postgres.Dao;
using WoodRun.Data.Postgres.Strategy;
using WoodRun.Schema.Errors;

namespace WoodRun.Data.Postgres.Entities;

public sealed class TagDao(IEntityDao inner, PostgresConnector connector) : EntityDaoDecorator(inner)
{
    public const string EntityName = "tags";

    private const string TagsField = "tags";
    private const string TagField = "tag";
    private const string MissingTagColumn = "the tags table has no tag column to select by";
    private const string Unsupported = "does not support insert/upsert/update/delete operations";

    private readonly TagPager _pager = new(connector);

    public override async Task<DataResult<DaoPage>> PageAsync(int? size, string? offset, DaoOptions options, CancellationToken cancellationToken, string? foreignField = null, JsonObject? foreignKey = null)
    {
        var pageSize = size ?? options.PageSize;
        if (pageSize < 1 || pageSize > options.MaxPageSize)
        {
            return DataResults.Fail<DaoPage>(DaoError.InvalidSize($"size must be an integer between 1 and {options.MaxPageSize}"));
        }

        return await _pager.PageAsync(pageSize, offset, null, cancellationToken);
    }

    public async Task<DataResult<DaoPage>> PageByTagAsync(string tag, int? size, string? offset, DaoOptions options, CancellationToken cancellationToken)
    {
        if (Schema.ValidateField(Schema.FieldsByName[TagField], tag) is { } invalid)
        {
            return DataResults.Fail<DaoPage>(DaoError.InvalidUnique(TagField, ErrorText.Of(invalid)));
        }

        return await _pager.PageAsync(size ?? options.PageSize, offset, tag, cancellationToken);
    }

    public override Task<DataResult<JsonObject>> InsertAsync(JsonObject entity, DaoOptions options, CancellationToken cancellationToken) => Refuse<JsonObject>();

    public override Task<DataResult<JsonObject>> UpdateAsync(JsonObject primaryKey, JsonObject entity, DaoOptions options, CancellationToken cancellationToken) => Refuse<JsonObject>();

    public override Task<DataResult<JsonObject>> UpdateByFieldAsync(string field, JsonNode value, JsonObject entity, DaoOptions options, CancellationToken cancellationToken) => NoTagColumn<JsonObject>();

    public override Task<DataResult<JsonObject>> UpsertAsync(JsonObject primaryKey, JsonObject entity, DaoOptions options, CancellationToken cancellationToken) => Refuse<JsonObject>();

    public override Task<DataResult<JsonObject>> UpsertByFieldAsync(string field, JsonNode value, JsonObject entity, DaoOptions options, CancellationToken cancellationToken) => NoTagColumn<JsonObject>();

    public override Task<DataResult<bool>> DeleteAsync(JsonObject primaryKey, DaoOptions options, CancellationToken cancellationToken) => Refuse<bool>();

    public override Task<DataResult<bool>> DeleteByFieldAsync(string field, JsonNode value, DaoOptions options, CancellationToken cancellationToken) => NoTagColumn<bool>();

    private static Task<DataResult<T>> NoTagColumn<T>() => Task.FromResult(DataResults.Fail<T>(DaoError.DatabaseError(MissingTagColumn)));

    private static Task<DataResult<T>> Refuse<T>() => Task.FromResult(DataResults.Fail<T>(Violations.Of(TagsField, Unsupported)));
}
