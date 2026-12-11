using System.Text;
using System.Text.Json.Nodes;
using WoodRun.Core.Lua;
using WoodRun.Data.Postgres.Connection;
using WoodRun.Data.Postgres.Dao;
using WoodRun.Data.Postgres.Strategy;
using WoodRun.Schema.Errors;

namespace WoodRun.Data.Postgres.Entities;

internal sealed class TagPager(PostgresConnector connector)
{
    private const string PageFirst = "SELECT entity_id, entity_name, tag, ordinality FROM tags, UNNEST(tags) WITH ORDINALITY AS t_tag (tag, ordinality) ORDER BY entity_id LIMIT $1";
    private const string PageNext = "SELECT entity_id, entity_name, tag, ordinality FROM tags, UNNEST(tags) WITH ORDINALITY AS t_tag (tag, ordinality) WHERE entity_id > $2::uuid OR (entity_id = $2::uuid AND ordinality > $3::bigint) ORDER BY entity_id LIMIT $1";
    private const string TagFirst = "SELECT entity_id, entity_name FROM tags WHERE $2 = ANY(tags) ORDER BY entity_id LIMIT $1";
    private const string TagNext = "SELECT entity_id, entity_name FROM tags WHERE entity_id > $3::uuid AND $2 = ANY(tags) ORDER BY entity_id LIMIT $1";
    private const string EntityIdColumn = "entity_id";
    private const string OrdinalityColumn = "ordinality";
    private const string TagColumn = "tag";
    private const string InvalidSize = "invalid tags page size";

    public async Task<DataResult<DaoPage>> PageAsync(int size, string? offset, string? tag, CancellationToken cancellationToken)
    {
        if (size < 1)
        {
            return DataResults.Fail<DaoPage>(DaoError.DatabaseError(InvalidSize));
        }

        var (sql, parameters, error) = Statement(size, offset, tag);
        if (error is not null)
        {
            return DataResults.Fail<DaoPage>(error);
        }

        var rows = await RawQuery.RowsAsync(connector, sql!, parameters!, cancellationToken);
        return rows.Error is { } failure ? DataResults.Fail<DaoPage>(failure) : DataResults.Ok(Page(rows.Value!, size, tag));
    }

    private static (string? Sql, List<object>? Parameters, DaoError? Error) Statement(int size, string? offset, string? tag)
    {
        var limit = (long)size + 1;
        if (offset is null)
        {
            return tag is null ? (PageFirst, [limit], null) : (TagFirst, [limit, tag], null);
        }

        var (values, reason) = PageToken.Decode(offset);
        if (values is null)
        {
            return (null, null, DaoError.InvalidOffset(offset, reason!));
        }

        var entityId = values.Count > 0 ? values[0]?.ToString() ?? "" : "";
        if (tag is not null)
        {
            return (TagNext, [limit, tag, entityId], null);
        }

        var ordinality = values.Count > 1 ? values[1]?.ToString() ?? "" : "";
        return (PageNext, [limit, entityId, ordinality], null);
    }

    private static DaoPage Page(List<JsonObject> rows, int size, string? tag)
    {
        var entities = new List<JsonObject>();
        JsonNode? lastOrdinality = null;
        for (var index = 0; index < rows.Count; index++)
        {
            if (index == size)
            {
                var token = new JsonArray(rows[size - 1][EntityIdColumn]?.DeepClone(), lastOrdinality?.DeepClone());
                return new DaoPage(entities, Encode(token));
            }

            var row = rows[index];
            lastOrdinality = row[OrdinalityColumn];
            row.Remove(OrdinalityColumn);
            if (tag is not null)
            {
                row[TagColumn] = tag;
            }

            entities.Add(row);
        }

        return new DaoPage(entities, null);
    }

    private static string Encode(JsonArray token)
    {
        if (token.Count == 2 && token[1] is null)
        {
            token.RemoveAt(1);
        }

        return Convert.ToBase64String(Encoding.UTF8.GetBytes(CjsonText.Encode(token))).TrimEnd('=');
    }
}
