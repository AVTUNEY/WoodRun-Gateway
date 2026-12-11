using System.Diagnostics;
using System.Text;
using Microsoft.AspNetCore.Http;
using WoodRun.Core.Snapshots;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Tracing.Instrumentation;
using WoodRun.Plugins.Observability.OpenTelemetry;
using TraceOptions = WoodRun.Pdk.Tracing.Instrumentation.TraceOptions;

namespace WoodRun.Plugins.Observability.Tests.OpenTelemetry;

public sealed class OutboundUrlTests
{
    [Theory]
    [InlineData("/test?filter=private-value&repeat=other-value", "/test?*")]
    [InlineData("/test?*", "/test?*")]
    [InlineData("/test", "/test")]
    public void Collector_payload_redacts_queries_from_outbound_HTTP_activities(string path, string expected)
    {
        const string origin = "https://upstream.test";
        using var options = TraceOptions.Create(["http_client"], 1, ["probe"])!;
        var spans = new RequestSpans(options, new PluginContext(new DefaultHttpContext(), ConfigSnapshot.Empty, "request", null));
        using var source = new ActivitySource("System.Net.Http");
        using (spans.Plugin("access", "probe"))
        using (var activity = source.StartActivity("request", ActivityKind.Client))
        {
            Assert.NotNull(activity);
            activity.SetTag("url.full", origin + path);
        }

        var span = Assert.Single(spans.Completed, candidate => candidate.Name == "woodrun.internal.request");
        var url = Assert.Single(span.Attributes, tag => tag.Key == "http.url");
        Assert.Equal(origin + expected, url.Text);
        var payload = Encoding.UTF8.GetString(OtlpExporter.Encode([new OtlpEntry([], spans.TraceId, span)]));
        Assert.Contains(origin + expected, payload, StringComparison.Ordinal);
        Assert.DoesNotContain("private-value", payload, StringComparison.Ordinal);
        Assert.DoesNotContain("other-value", payload, StringComparison.Ordinal);
    }
}
