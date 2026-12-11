using System.Text.Json.Nodes;
using WoodRun.Pdk.Tracing;

namespace WoodRun.Pdk.Tests.Tracing;

internal static class TraceContextJson
{
    public static TraceContext FromSpec(JsonObject context) => new()
    {
        TraceId = Id(context, "trace_id"),
        SpanId = Id(context, "span_id"),
        ParentId = Id(context, "parent_id"),
        ShouldSample = context["should_sample"]?.GetValue<bool>(),
        Flags = context["flags"]?.GetValue<string>(),
        W3cFlags = context["w3c_flags"]?.GetValue<int>(),
        ReuseSpanId = context["reuse_span_id"]?.GetValue<bool>() == true,
        SingleHeader = context["single_header"]?.GetValue<bool>() == true,
        TraceIdOriginalSize = context["trace_id_original_size"]?.GetValue<int>(),
        Baggage = context["baggage"] is JsonObject baggage
            ? [.. baggage.Select(static entry => new KeyValuePair<string, string>(entry.Key, entry.Value!.GetValue<string>()))]
            : null,
    };

    public static JsonObject ToSpec(TraceContext context)
    {
        var json = new JsonObject();
        AddId(json, "trace_id", context.TraceId);
        AddId(json, "span_id", context.SpanId);
        AddId(json, "parent_id", context.ParentId);
        Add(json, "should_sample", context.ShouldSample);
        Add(json, "flags", context.Flags);
        Add(json, "w3c_flags", context.W3cFlags);
        Add(json, "reuse_span_id", context.ReuseSpanId ? true : (bool?)null);
        Add(json, "single_header", context.SingleHeader ? true : (bool?)null);
        Add(json, "trace_id_original_size", context.TraceIdOriginalSize);
        if (context.Baggage is { } baggage)
        {
            var entries = new JsonObject();
            foreach (var (key, value) in baggage)
            {
                entries[key] = value;
            }

            json["baggage"] = entries;
        }

        return json;
    }

    private static byte[]? Id(JsonObject context, string name) =>
        context[name]?.GetValue<string>() is { } hex ? TraceIds.FromHex(hex) : null;

    private static void AddId(JsonObject json, string name, byte[]? id)
    {
        if (id is not null)
        {
            json[name] = TraceIds.ToHex(id);
        }
    }

    private static void Add<T>(JsonObject json, string name, T? value)
    {
        if (value is not null)
        {
            json[name] = JsonValue.Create(value);
        }
    }
}
