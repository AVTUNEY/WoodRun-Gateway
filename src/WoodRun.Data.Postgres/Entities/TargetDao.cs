using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Data.Postgres.Dao;
using WoodRun.Data.Postgres.Strategy;
using WoodRun.Schema.Errors;

namespace WoodRun.Data.Postgres.Entities;

public sealed class TargetDao(IEntityDao inner) : EntityDaoDecorator(inner)
{
    public const string EntityName = "targets";

    private const string TargetField = "target";
    private const string UpstreamField = "upstream";
    private const string IdField = "id";
    private const string CreatedAtField = "created_at";
    private const int ReadBatchSize = 1000;
    private const string InvalidOffset = "invalid targets offset";

    public override Task<DataResult<JsonObject>> InsertAsync(JsonObject entity, DaoOptions options, CancellationToken cancellationToken)
    {
        if (entity[TargetField] is JsonValue value && value.TryGetValue<string>(out var target))
        {
            if (TargetFormat.Format(target) is not { } formatted)
            {
                return Task.FromResult(DataResults.Fail<JsonObject>(InvalidTargetError()));
            }

            entity[TargetField] = formatted;
        }

        return Inner.InsertAsync(entity, options, cancellationToken);
    }

    public override async Task<DataResult<JsonObject>> SelectAsync(JsonObject primaryKeyOrEntity, DaoOptions options, CancellationToken cancellationToken)
    {
        var result = await Inner.SelectAsync(primaryKeyOrEntity, options, cancellationToken);
        return result.Value is { } target && FormatStored(target) is { } error ? DataResults.Fail<JsonObject>(error) : result;
    }

    public async Task<DataResult<List<JsonObject>>> SelectByUpstreamRawAsync(JsonObject upstreamKey, DaoOptions options, CancellationToken cancellationToken)
    {
        var targets = new List<JsonObject>();
        string? offset = null;
        do
        {
            var page = await Inner.PageAsync(ReadBatchSize, offset, options, cancellationToken, UpstreamField, upstreamKey);
            if (page.Error is { } error)
            {
                return DataResults.Fail<List<JsonObject>>(error);
            }

            targets.AddRange(page.Value!.Entities);
            offset = page.Value.Offset;
        }
        while (offset is not null);

        if (targets.Select(FormatStored).FirstOrDefault(static error => error is not null) is { } formatError)
        {
            return DataResults.Fail<List<JsonObject>>(formatError);
        }

        targets.Sort(static (left, right) => CompareCreation(left, right));
        return DataResults.Ok(targets);
    }

    public async Task<DataResult<DaoPage>> PageForUpstreamRawAsync(JsonObject upstreamKey, int? size, string? offset, DaoOptions options, CancellationToken cancellationToken)
    {
        var page = await Inner.PageAsync(size, offset, options, cancellationToken, UpstreamField, upstreamKey);
        if (page.Value is { } targets && targets.Entities.Select(FormatStored).FirstOrDefault(static error => error is not null) is { } formatError)
        {
            return DataResults.Fail<DaoPage>(formatError);
        }

        return page;
    }

    public async Task<DataResult<DaoPage>> PageForUpstreamAsync(JsonObject upstreamKey, int? size, string? offset, DaoOptions options, CancellationToken cancellationToken)
    {
        var all = await SelectByUpstreamRawAsync(upstreamKey, options, cancellationToken);
        if (all.Error is { } error)
        {
            return DataResults.Fail<DaoPage>(error);
        }

        if (!TryParseOffset(offset, out var start))
        {
            return DataResults.Fail<DaoPage>(DaoError.DatabaseError(InvalidOffset));
        }

        var active = LatestPerTarget(all.Value!);
        var pageSize = Math.Min(size ?? options.PageSize, options.MaxPageSize);
        var page = active.Skip(Math.Max(start, 0)).Take(Math.Max(pageSize, 0)).ToList();
        var next = start + pageSize < active.Count && start + pageSize >= 0 ? (start + pageSize).ToString(CultureInfo.InvariantCulture) : null;
        return DataResults.Ok(new DaoPage(page, next));
    }

    public async Task<DataResult<JsonObject>> SelectByUpstreamFilterAsync(JsonObject upstreamKey, string? id, string? target, DaoOptions options, CancellationToken cancellationToken)
    {
        var all = await SelectByUpstreamRawAsync(upstreamKey, options, cancellationToken);
        if (all.Error is { } error)
        {
            return DataResults.Fail<JsonObject>(error);
        }

        var match = all.Value!.LastOrDefault(row => (id is not null && Text(row, IdField) == id) || (target is not null && Text(row, TargetField) == target));
        return DataResults.Ok(match);
    }

    private static List<JsonObject> LatestPerTarget(List<JsonObject> targets)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var latest = new List<JsonObject>();
        for (var index = targets.Count - 1; index >= 0; index--)
        {
            if (seen.Add(Text(targets[index], TargetField) ?? ""))
            {
                latest.Add(targets[index]);
            }
        }

        return latest;
    }

    private static bool TryParseOffset(string? offset, out int start)
    {
        start = 0;
        return offset is null || int.TryParse(offset, NumberStyles.Integer, CultureInfo.InvariantCulture, out start);
    }

    private static DaoError? FormatStored(JsonObject target)
    {
        if (Text(target, TargetField) is not { } text)
        {
            return null;
        }

        if (TargetFormat.Format(text) is not { } formatted)
        {
            return InvalidTargetError();
        }

        target[TargetField] = formatted;
        return null;
    }

    private static int CompareCreation(JsonObject left, JsonObject right)
    {
        var byTime = CreatedAt(left).CompareTo(CreatedAt(right));
        return byTime != 0 ? byTime : string.CompareOrdinal(Text(left, IdField), Text(right, IdField));
    }

    private static double CreatedAt(JsonObject target) =>
        target[CreatedAtField] is JsonValue value && value.GetValueKind() == JsonValueKind.Number
            ? double.Parse(value.ToJsonString(), CultureInfo.InvariantCulture)
            : 0;

    private static string? Text(JsonObject row, string field) =>
        row[field] is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    private static DaoError InvalidTargetError() =>
        Violations.Of(TargetField, TargetFormat.InvalidTarget);
}
