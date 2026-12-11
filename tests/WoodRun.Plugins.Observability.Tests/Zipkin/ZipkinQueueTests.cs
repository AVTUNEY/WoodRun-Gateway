using System.Net;
using WoodRun.Plugins.Observability.Tests.Support;

namespace WoodRun.Plugins.Observability.Tests.Zipkin;

public sealed class ZipkinQueueTests
{
    private const int MaxBatchSize = 10;
    private const int Requests = 10;
    private const int SpansPerRequest = 3;

    [Fact(DisplayName = "queueing behavior batches spans from multiple requests")]
    public async Task Batches_spans_from_multiple_requests()
    {
        await using var zipkin = await ZipkinEnvironment.StartAsync(static (endpoint, port) => ZipkinConfigs.Single(
            port,
            ZipkinConfigs.Plugin($$$"""{"sample_ratio":1,"http_endpoint":"{{{endpoint}}}","static_tags":[{"name":"static","value":"ok"}],"default_header_type":"b3-single","phase_duration_flavor":"tags","queue":{"max_batch_size":{{{MaxBatchSize}}},"max_coalescing_delay":10}}""", """
                "protocols":["http"],
                """)));

        for (var request = 0; request < Requests; request++)
        {
            var response = await zipkin.GetAsync("http-route", "/", ("x-b3-sampled", "1"), ("zipkin-tags", "foo=bar; baz=qux"));
            Assert.Equal(HttpStatusCode.OK, response.Status);
        }

        await zipkin.Collector.ServiceSpansAsync(ZipkinConfigs.HttpService, SpansPerRequest * Requests, 0);
        Assert.True(await zipkin.Gateway.Logs.HasLineAsync("zipkin batch size: " + MaxBatchSize));
    }
}
