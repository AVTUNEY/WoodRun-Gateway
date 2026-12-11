using Microsoft.AspNetCore.Http;
using Npgsql;
using WoodRun.Core.Snapshots;
using WoodRun.Data.Postgres.Connection;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Tracing.Instrumentation;

namespace WoodRun.Data.Postgres.Tests.Tracing;

public sealed class DatabaseSpanTests(PostgresServer server)
{
    [Fact]
    public async Task Database_instrumentation_records_the_parameterized_query_inside_a_plugin()
    {
        var settings = await server.CreateDatabaseAsync();
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connector = await PostgresConnector.ConnectAsync(settings, cancellationToken);
        using var options = TraceOptions.Create(["db_query"], 1, [])!;
        var spans = new RequestSpans(options, new PluginContext(new DefaultHttpContext(), ConfigSnapshot.Empty, "test", null));
        const string sql = "SELECT $1::integer";
        using (spans.Plugin("access", "probe"))
        {
            await connector.ExecuteAsync(sql, cancellationToken, new NpgsqlParameter<int> { TypedValue = 5 });
        }

        var query = Assert.Single(spans.Completed, span => span.Name == "woodrun.database.query");
        Assert.Equal(spans.Root.Id, query.ParentId);
        Assert.Contains(query.Attributes, tag => tag.Key == "db.statement" && tag.Text == sql);
    }
}
