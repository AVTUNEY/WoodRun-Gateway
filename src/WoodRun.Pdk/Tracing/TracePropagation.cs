using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using WoodRun.Pdk.Requests;

namespace WoodRun.Pdk.Tracing;

public static class TracePropagation
{
    public static TraceExtraction Extract(PropagationSettings settings, IHeaderDictionary headers, Action<string>? warn = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var traceHeaders = new TraceHeaders(headers, warn);
        TraceContext? context = null;
        foreach (var format in settings.Extract ?? [])
        {
            context = TraceExtractors.Extract(format, traceHeaders);
            if (context is { IsEmpty: false })
            {
                return new TraceExtraction(context, format);
            }
        }

        return new TraceExtraction(context ?? new TraceContext(), null);
    }

    public static void Clear(PropagationSettings settings, ServiceRequest request)
    {
        ArgumentNullException.ThrowIfNull(settings);
        foreach (var header in settings.Clear ?? [])
        {
            request.ClearHeader(header);
        }
    }

    public static JsonObject? Inject(PropagationSettings settings, TraceExtraction extraction, ServiceRequest request, Action<string>? error = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        JsonObject? formats = null;
        var headers = new List<KeyValuePair<string, string>>();
        foreach (var format in settings.Inject ?? [])
        {
            headers.Clear();
            var injection = TraceInjectors.Inject(InjectorName(format, settings, extraction), extraction.Context, headers);
            if (injection.Error is { } message)
            {
                error?.Invoke(message);
                continue;
            }

            foreach (var (header, value) in headers)
            {
                request.SetHeader(header, value);
            }

            formats ??= [];
            if (injection.TraceId is { } traceId)
            {
                formats[injection.FormatKey!] = traceId;
            }
        }

        return formats;
    }

    private static string InjectorName(string format, PropagationSettings settings, TraceExtraction extraction)
    {
        if (format != TraceFormats.Preserve)
        {
            return format;
        }

        var preserved = extraction.Format ?? settings.DefaultFormat;
        return preserved == TraceFormats.B3 && extraction.Context.SingleHeader ? TraceFormats.B3Single : preserved;
    }
}
