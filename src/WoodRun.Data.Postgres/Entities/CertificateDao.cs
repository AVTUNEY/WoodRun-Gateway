using System.Text.Json.Nodes;
using WoodRun.Data.Postgres.Dao;
using WoodRun.Data.Postgres.Strategy;
using WoodRun.Schema.Errors;

namespace WoodRun.Data.Postgres.Entities;

public sealed class CertificateDao(IEntityDao inner, IEntityDao snis) : EntityDaoDecorator(inner)
{
    public const string EntityName = "certificates";

    private const string IdField = "id";

    private readonly SniLists _snis = new(snis);

    public override async Task<DataResult<JsonObject>> InsertAsync(JsonObject entity, DaoOptions options, CancellationToken cancellationToken)
    {
        var (names, error) = SniLists.Parse(entity[SniLists.SnisField], entity.ContainsKey(SniLists.SnisField));
        error ??= names is null ? null : await _snis.CheckIsNewAsync(names, null, cancellationToken);
        if (error is not null)
        {
            return DataResults.Fail<JsonObject>(error);
        }

        var inserted = await Inner.InsertAsync(entity, options, cancellationToken);
        if (inserted.Value is not { } certificate)
        {
            return inserted;
        }

        certificate[SniLists.SnisField] = SniLists.ToArray(names ?? []);
        var listError = names is null ? null : await _snis.InsertListAsync(IdOf(certificate), names, cancellationToken);
        return listError is null ? inserted : DataResults.Fail<JsonObject>(listError);
    }

    public override Task<DataResult<JsonObject>> UpdateAsync(JsonObject primaryKey, JsonObject entity, DaoOptions options, CancellationToken cancellationToken) =>
        WriteAsync(primaryKey, entity, (key, values) => Inner.UpdateAsync(key, values, options, cancellationToken), cancellationToken);

    public override Task<DataResult<JsonObject>> UpsertAsync(JsonObject primaryKey, JsonObject entity, DaoOptions options, CancellationToken cancellationToken) =>
        WriteAsync(primaryKey, entity, (key, values) => Inner.UpsertAsync(key, values, options, cancellationToken), cancellationToken);

    public async Task<DataResult<JsonObject>> SelectWithNameListAsync(JsonObject primaryKey, DaoOptions options, CancellationToken cancellationToken)
    {
        var selected = await Inner.SelectAsync(primaryKey, options, cancellationToken);
        if (selected.Error is not null)
        {
            return selected;
        }

        if (selected.Value is not { } certificate)
        {
            return DataResults.Fail<JsonObject>(DaoError.NotFound(Schema.ExtractPrimaryKeyValues(primaryKey)));
        }

        return await WithNamesAsync(certificate, cancellationToken);
    }

    public override async Task<DataResult<DaoPage>> PageAsync(int? size, string? offset, DaoOptions options, CancellationToken cancellationToken, string? foreignField = null, JsonObject? foreignKey = null)
    {
        var page = await Inner.PageAsync(size, offset, options, cancellationToken, foreignField, foreignKey);
        foreach (var certificate in page.Value?.Entities ?? [])
        {
            if ((await WithNamesAsync(certificate, cancellationToken)).Error is { } error)
            {
                return DataResults.Fail<DaoPage>(error);
            }
        }

        return page;
    }

    public override async Task<DataResult<bool>> DeleteAsync(JsonObject primaryKey, DaoOptions options, CancellationToken cancellationToken)
    {
        var names = await _snis.ListForCertificateAsync(IdOf(primaryKey), cancellationToken);
        var error = names.Error ?? await _snis.DeleteListAsync(names.Value!, cancellationToken);
        return error is null ? await Inner.DeleteAsync(primaryKey, options, cancellationToken) : DataResults.Fail<bool>(error);
    }

    private async Task<DataResult<JsonObject>> WriteAsync(JsonObject primaryKey, JsonObject entity, Func<JsonObject, JsonObject, Task<DataResult<JsonObject>>> write, CancellationToken cancellationToken)
    {
        var (names, error) = SniLists.Parse(entity[SniLists.SnisField], entity.ContainsKey(SniLists.SnisField));
        error ??= names is null ? null : await _snis.CheckIsNewAsync(names, IdOf(primaryKey), cancellationToken);
        if (error is not null)
        {
            return DataResults.Fail<JsonObject>(error);
        }

        var written = await write(primaryKey, entity);
        if (written.Value is not { } certificate)
        {
            return written;
        }

        if (names is null)
        {
            return await WithNamesAsync(certificate, cancellationToken);
        }

        certificate[SniLists.SnisField] = SniLists.ToArray(names);
        var listError = await _snis.UpdateListAsync(IdOf(primaryKey), names, cancellationToken);
        return listError is null ? written : DataResults.Fail<JsonObject>(listError);
    }

    private async Task<DataResult<JsonObject>> WithNamesAsync(JsonObject certificate, CancellationToken cancellationToken)
    {
        var names = await _snis.ListForCertificateAsync(IdOf(certificate), cancellationToken);
        if (names.Error is { } error)
        {
            return DataResults.Fail<JsonObject>(error);
        }

        certificate[SniLists.SnisField] = SniLists.ToArray(names.Value!);
        return DataResults.Ok(certificate);
    }

    private static string IdOf(JsonObject entity) =>
        entity[IdField] is JsonValue value && value.TryGetValue<string>(out var id) ? id : "";
}
