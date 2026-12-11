using System.Text.Json.Nodes;
using WoodRun.Schema.Errors;

namespace WoodRun.Data.Postgres.Strategy;

internal sealed class StrategyPager(TableLayout layout, StrategyExecutor executor)
{
    public async Task<DataResult<StrategyPage>> PageAsync(PageRequest request, StrategyOptions options, CancellationToken cancellationToken)
    {
        var builder = new SqlCommandBuilder(layout, options);
        var conditions = new List<string?>();
        if (request.ForeignField is { } field && layout.Foreign.TryGetValue(field, out var foreignColumns))
        {
            conditions.Add(builder.KeyCondition(foreignColumns, RowCollapse.Apply(layout, new JsonObject { [field] = request.ForeignKey?.DeepClone() })));
        }
        else if (request.Tags is { } tags)
        {
            var tagArray = new JsonArray([.. tags.Select(static tag => (JsonNode?)JsonValue.Create(tag))]);
            conditions.Add(string.Concat("tags ", request.TagsAny ? "&&" : "@>", " ", builder.Bind(tagArray, ColumnKind.TextArray)));
        }

        if (request.Offset is { } offset)
        {
            var (values, error) = PageToken.Decode(offset);
            if (values is null)
            {
                return DataResults.Fail<StrategyPage>(DaoError.InvalidOffset(offset, error!));
            }

            conditions.Add(builder.KeyCondition(layout.PrimaryKey, TokenRow(values), ">"));
        }

        var limit = builder.Bind(JsonValue.Create(request.Size + 1), ColumnKind.WholeNumber);
        var sql = $"SELECT {builder.SelectList()} FROM {layout.Escaped}{builder.Where([.. conditions])} ORDER BY {builder.OrderByPrimaryKey()} LIMIT {limit}";
        var result = await executor.RowsAsync(builder, sql, null, null, cancellationToken);
        return result.Error is { } failure ? DataResults.Fail<StrategyPage>(failure) : DataResults.Ok<StrategyPage>(Page(result.Value!, request.Size));
    }

    private StrategyPage Page(List<JsonObject> rows, int size)
    {
        if (rows.Count <= size)
        {
            return new StrategyPage(rows, null);
        }

        var page = rows.GetRange(0, size);
        return new StrategyPage(page, PageToken.Encode(page[^1], layout));
    }

    private JsonObject TokenRow(JsonArray values)
    {
        var row = new JsonObject();
        for (var index = 0; index < layout.PrimaryKey.Count; index++)
        {
            row[layout.PrimaryKey[index].Name] = index < values.Count ? values[index]?.DeepClone() : null;
        }

        return row;
    }
}
