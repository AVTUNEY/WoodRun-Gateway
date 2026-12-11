using System.Text.Json.Nodes;
using Npgsql;
using WoodRun.Data.Postgres.Connection;
using WoodRun.Data.Postgres.Strategy;
using WoodRun.Schema.Errors;

namespace WoodRun.Data.Postgres.Entities;

internal static class RawQuery
{
    public static async Task<DataResult<List<JsonObject>>> RowsAsync(PostgresConnector connector, string sql, IReadOnlyList<object> parameters, CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await connector.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(sql, connection);
            foreach (var parameter in parameters)
            {
                command.Parameters.Add(new NpgsqlParameter { Value = parameter });
            }

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            var rows = new List<JsonObject>();
            while (await reader.ReadAsync(cancellationToken))
            {
                rows.Add(Row(reader));
            }

            return DataResults.Ok(rows);
        }
        catch (PostgresException exception)
        {
            return DataResults.Fail<List<JsonObject>>(DaoError.DatabaseError(StrategyErrors.Text(exception)));
        }
    }

    private static JsonObject Row(NpgsqlDataReader reader)
    {
        var row = new JsonObject();
        for (var index = 0; index < reader.FieldCount; index++)
        {
            row[reader.GetName(index)] = reader.IsDBNull(index) ? null : Value(reader.GetValue(index));
        }

        return row;
    }

    private static JsonValue? Value(object value) => value switch
    {
        Guid id => JsonValue.Create(id.ToString()),
        string text => JsonValue.Create(text),
        long number => JsonValue.Create(number),
        int number => JsonValue.Create(number),
        _ => JsonValue.Create(value.ToString()),
    };
}
