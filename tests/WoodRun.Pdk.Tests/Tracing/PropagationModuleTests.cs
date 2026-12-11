using Microsoft.AspNetCore.Http;
using WoodRun.Core.Snapshots;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Tracing;

namespace WoodRun.Pdk.Tests.Tracing;

public sealed class PropagationModuleTests
{
    public static TheoryData<ModuleCase> Cases() => [.. ModuleCases.All()];

    [Theory]
    [MemberData(nameof(Cases))]
    public void Propagate_UpdatesHeaders(ModuleCase item)
    {
        var http = new DefaultHttpContext();
        foreach (var (name, value) in item.Request)
        {
            http.Request.Headers[name] = value;
        }

        var context = new PluginContext(http, ConfigSnapshot.Empty, "request", null);
        var warnings = new List<string>();
        var errors = new List<string>();

        var extraction = TracePropagation.Extract(item.Settings, http.Request.Headers, warnings.Add);
        extraction = extraction with { Context = item.Callback(extraction.Context) };
        TracePropagation.Clear(item.Settings, context.ServiceRequest);
        TracePropagation.Inject(item.Settings, extraction, context.ServiceRequest, errors.Add);

        Assert.Empty(warnings);
        Assert.Empty(errors);
        var actual = http.Request.Headers.ToDictionary(static header => header.Key.ToLowerInvariant(), static header => header.Value.ToString());
        Assert.Equal(item.Expected.OrderBy(static header => header.Key, StringComparer.Ordinal), actual.OrderBy(static header => header.Key, StringComparer.Ordinal));
    }

    [Fact]
    public void Propagate_ReportsInjectionErrors()
    {
        var http = new DefaultHttpContext();
        var context = new PluginContext(http, ConfigSnapshot.Empty, "request", null);
        var errors = new List<string>();
        var settings = new PropagationSettings { Extract = [], Inject = ["w3c", "b3"] };

        var formats = TracePropagation.Inject(settings, new TraceExtraction(new TraceContext(), null), context.ServiceRequest, errors.Add);

        Assert.Equal(["w3c injector context is invalid: field trace_id not found in context"], errors);
        Assert.Equal("""{"b3":""}""", formats?.ToJsonString());
        Assert.Equal("0", http.Request.Headers["x-b3-sampled"].ToString());
    }
}
