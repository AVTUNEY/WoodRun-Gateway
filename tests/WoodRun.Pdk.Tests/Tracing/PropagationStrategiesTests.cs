using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using WoodRun.Pdk.Tracing;

namespace WoodRun.Pdk.Tests.Tracing;

public sealed class PropagationStrategiesTests
{
    public static TheoryData<StrategyCase> ExtractionCases() =>
        [.. StrategyCase.All().Where(static item => item.Extract && item.Headers is not null && (item.Context is not null || item.Error is not null))];

    public static TheoryData<StrategyCase> InjectionCases() =>
        [.. StrategyCase.All().Where(static item => item.Inject && item.Context is not null && (item.Headers is not null || item.Error is not null))];

    public static TheoryData<string> Extractors() => [.. TraceFormats.Extractors];

    [Theory]
    [MemberData(nameof(Extractors))]
    public void Extract_WithoutHeaders_ReturnsNothing(string extractor)
    {
        var warnings = new List<string>();

        var context = TraceExtractors.Extract(extractor, new TraceHeaders(new HeaderDictionary(), warnings.Add));

        Assert.Null(context);
        Assert.Empty(warnings);
    }

    [Theory]
    [MemberData(nameof(ExtractionCases))]
    public void Extract_MatchesSpec(StrategyCase item)
    {
        var warnings = new List<string>();

        var context = TraceExtractors.Extract(item.Extractor, new TraceHeaders(Headers(item.Headers!), warnings.Add));

        if (item.Error is { } error)
        {
            Assert.Contains(error, warnings);
            return;
        }

        Assert.NotNull(context);
        Assert.Empty(warnings);
        AssertJson(item.Context!, TraceContextJson.ToSpec(context));
    }

    [Theory]
    [MemberData(nameof(InjectionCases))]
    public void Inject_MatchesSpec(StrategyCase item)
    {
        var headers = new List<KeyValuePair<string, string>>();

        var injection = TraceInjectors.Inject(item.Injector, TraceContextJson.FromSpec(item.Context!), headers);

        if (item.Error is { } error)
        {
            Assert.Null(injection.TraceId);
            Assert.Equal(error, injection.Error);
            return;
        }

        Assert.Null(injection.Error);
        Assert.Equal(item.Extractor, injection.FormatKey);
        Assert.Equal(item.TraceId, injection.TraceId);
        var injected = new JsonObject();
        foreach (var (name, value) in headers)
        {
            injected[name] = value;
        }

        AssertJson(item.Headers!, injected);
    }

    private static HeaderDictionary Headers(JsonObject source)
    {
        var headers = new HeaderDictionary();
        foreach (var (name, value) in source)
        {
            headers[name] = value is JsonArray values
                ? new StringValues([.. values.Select(static entry => entry!.GetValue<string>())])
                : new StringValues(value!.GetValue<string>());
        }

        return headers;
    }

    private static void AssertJson(JsonObject expected, JsonObject actual) =>
        Assert.True(JsonNode.DeepEquals(expected, actual), $"expected {expected.ToJsonString()}\n  actual {actual.ToJsonString()}");
}
