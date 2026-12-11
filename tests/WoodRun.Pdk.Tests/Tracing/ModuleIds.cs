using WoodRun.Pdk.Tracing;

namespace WoodRun.Pdk.Tests.Tracing;

internal static class ModuleIds
{
    public const string TraceId16W3c = "0af7651916cd43dd8448eb211c80319c";
    public const string TraceId8W3cDecimal = "9532127138774266268";
    public const string SpanId8W3c = "b7ad6b7169203331";
    public const string SpanId8W3cDecimal = "13235353014750950193";
    public const string TraceId16B3 = "dc9d1b0ccedf0ecaf4f26ffab84d4f5e";
    public const string TraceId8B3 = "f4f26ffab84d4f5e";
    public const string SpanId8B3 = "b7ad6b7169203332";
    public const string SpanId8B3Parent = "f4f26ffab84d4f5f";
    public const string TraceId16Jaeger = "f744b23fe9aa64f08255043ba51848db";
    public const string SpanId8Jaeger = "f4f26ffab84d4f60";
    public const string SpanId8JaegerParent = "f4f26ffab84d4f61";
    public const string Padding = "0000000000000000";

    public static IReadOnlyDictionary<string, string> Headers1 { get; } = new Dictionary<string, string>
    {
        ["traceparent"] = $"00-{TraceId16W3c}-{SpanId8W3c}-01",
        ["x-b3-traceid"] = TraceId16B3,
        ["x-b3-spanid"] = SpanId8B3,
        ["x-b3-sampled"] = "1",
        ["x-b3-parentspanid"] = SpanId8B3Parent,
        ["uber-trace-id"] = $"{TraceId16Jaeger}:{SpanId8Jaeger}:{SpanId8JaegerParent}:01",
    };

    public static IReadOnlyDictionary<string, string> Headers2 { get; } = new Dictionary<string, string>
    {
        ["x-b3-traceid"] = TraceId8B3,
        ["x-b3-spanid"] = SpanId8B3,
        ["x-b3-sampled"] = "1",
        ["x-b3-parentspanid"] = SpanId8B3Parent,
    };

    public static string Transform(string id)
    {
        var last = id[^1] + 1 < 'f' ? (char)(id[^1] + 1) : '0';
        return string.Concat(id.AsSpan(0, id.Length - 1), new string(last, 1));
    }

    public static byte[]? Transform(byte[]? id) => id is null ? null : TraceIds.FromHex(Transform(TraceIds.ToHex(id)));

    public static TraceContext Identity(TraceContext context) => context;

    public static TraceContext Fixed(TraceContext context) => new()
    {
        TraceId = TraceIds.FromHex("0af7651916cd43dd8448eb211c80319d"),
        SpanId = TraceIds.FromHex("8448eb211c80319e"),
        ShouldSample = true,
    };

    public static TraceContext TransformIds(TraceContext context)
    {
        context.TraceId = Transform(context.TraceId);
        context.SpanId = Transform(context.SpanId);
        return context;
    }

    public static TraceContext TransformAll(TraceContext context)
    {
        context.ParentId = Transform(context.ParentId);
        return TransformIds(context);
    }

    public static IReadOnlyDictionary<string, string> Merge(IReadOnlyDictionary<string, string> headers, params (string Name, string Value)[] updates)
    {
        var merged = new Dictionary<string, string>(headers);
        foreach (var (name, value) in updates)
        {
            merged[name] = value;
        }

        return merged;
    }
}
