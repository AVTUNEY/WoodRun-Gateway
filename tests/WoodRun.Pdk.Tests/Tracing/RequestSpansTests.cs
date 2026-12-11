using Microsoft.AspNetCore.Http;
using WoodRun.Core.Snapshots;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Tracing;
using WoodRun.Pdk.Tracing.Instrumentation;
using ActivityKind = System.Diagnostics.ActivityKind;
using ActivitySource = System.Diagnostics.ActivitySource;

namespace WoodRun.Pdk.Tests.Tracing;

public sealed class RequestSpansTests
{
    [Theory]
    [InlineData("0000000000000080", 0.5, false)]
    [InlineData("000000000000007f", 0.5, true)]
    [InlineData("ffffffffffffffff", 1, true)]
    [InlineData("0000000000000000", 0, false)]
    public void Sampling_uses_the_first_eight_bytes_of_the_trace_id(string hex, double rate, bool expected) =>
        Assert.Equal(expected, RequestSpans.Decide(Convert.FromHexString(hex), rate));

    [Theory]
    [InlineData(false, 1, false)]
    [InlineData(true, 0, false)]
    [InlineData(null, 1, true)]
    public void Parent_refusal_and_plugin_rate_control_the_propagated_flag(bool? incoming, double rate, bool sampled)
    {
        using var options = TraceOptions.Create(["router"], 1, [])!;
        var context = new PluginContext(new DefaultHttpContext(), ConfigSnapshot.Empty, "test", null);
        var spans = new RequestSpans(options, context);
        var parent = TraceIds.NewSpanId();
        var traceId = TraceIds.NewTraceId();
        var headers = new TraceContext { TraceId = traceId, SpanId = parent, ShouldSample = incoming };
        spans.Propagate(headers, rate);
        Assert.Equal(traceId, spans.TraceId);
        Assert.Equal(parent, spans.Root.ParentId);
        Assert.Equal(spans.Root.Id, headers.SpanId);
        Assert.Equal(sampled, spans.Sampled);
        Assert.Equal(sampled, headers.ShouldSample);
        Assert.Null(spans.Begin("dns_query", "woodrun.dns", 3));
    }

    [Fact]
    public void Database_queries_belong_to_the_active_plugin_and_stop_with_its_invocation()
    {
        using var options = TraceOptions.Create(["db_query", "plugin_access"], 1, ["probe"])!;
        var spans = new RequestSpans(options, new PluginContext(new DefaultHttpContext(), ConfigSnapshot.Empty, "test", null));
        using var source = new ActivitySource("Npgsql");
        using (spans.Plugin("access", "probe"))
        {
            using var query = source.StartActivity("select", ActivityKind.Client);
            Assert.NotNull(query);
            query.SetTag("db.query.text", "select 1");
        }

        using var outside = source.StartActivity("outside", ActivityKind.Client);
        var db = Assert.Single(spans.Completed, span => span.Name == "woodrun.database.query");
        var plugin = Assert.Single(spans.Completed, span => span.Name == "woodrun.access.plugin.probe");
        Assert.Equal(plugin.Id, db.ParentId);
        Assert.Contains(db.Attributes, attribute => attribute.Key == "db.statement" && attribute.Text == "select 1");
        Assert.True(db.Ended >= db.Started);
    }
}
