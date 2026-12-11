using System.Text.Json.Nodes;
using Npgsql;
using WoodRun.Data.Postgres.Connection;

namespace WoodRun.Data.Postgres.Strategy;

internal sealed class StrategyExecutor(PostgresConnector connector, TableLayout layout)
{
    public async Task<DataResult<List<JsonObject>>> RowsAsync(SqlCommandBuilder builder, string sql, JsonObject? primaryKey, JsonObject? entity, CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await connector.OpenAsync(cancellationToken);
            await using var command = builder.Build(connection, sql);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            var rows = new List<JsonObject>();
            while (await reader.ReadAsync(cancellationToken))
            {
                rows.Add(RowReader.Read(reader, layout));
            }

            return DataResults.Ok<List<JsonObject>>(rows);
        }
        catch (PostgresException exception)
        {
            return DataResults.Fail<List<JsonObject>>(StrategyErrors.Map(layout, exception, primaryKey, entity));
        }
    }

    public async Task<DataResult<int>> AffectedAsync(SqlCommandBuilder builder, string sql, JsonObject? primaryKey, CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await connector.OpenAsync(cancellationToken);
            await using var command = builder.Build(connection, sql);
            return DataResults.Ok<int>(await command.ExecuteNonQueryAsync(cancellationToken));
        }
        catch (PostgresException exception)
        {
            return DataResults.Fail<int>(StrategyErrors.Map(layout, exception, primaryKey, null));
        }
    }
}
