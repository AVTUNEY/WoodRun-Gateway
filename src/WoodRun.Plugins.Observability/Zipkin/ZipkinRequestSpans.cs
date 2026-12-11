using System.Security.Cryptography;
using Microsoft.AspNetCore.Http;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Streams;
using WoodRun.Pdk.Tracing;

namespace WoodRun.Plugins.Observability.Zipkin;

internal sealed class ZipkinRequestSpans(ZipkinConfig config, ZipkinLog log)
{
    public const long MicrosecondsPerMillisecond = 1000;

    private const string StreamSpanName = "stream";
    private const string Http10 = "HTTP/1.0";
    private const string Http10Text = "HTTP/1";

    public ZipkinRequestState ForHttp(PluginContext context, TraceContext extracted)
    {
        ArgumentNullException.ThrowIfNull(context);
        var reuse = extracted.ReuseSpanId;
        var request = context.Request;
        var method = request.Method;
        var path = request.Path;
        var span = new ZipkinSpan(
            ZipkinSpan.Server,
            context.Log.StartedAtMilliseconds * MicrosecondsPerMillisecond,
            extracted.ShouldSample ?? Sample(),
            extracted.TraceId ?? NewTraceId(),
            (reuse ? extracted.SpanId : null) ?? TraceIds.NewSpanId(),
            reuse ? extracted.ParentId : extracted.SpanId)
        {
            Baggage = extracted.Baggage,
            Ip = context.Client.ForwardedIp?.ToString(),
            Port = context.Client.Port,
        };
        span.SetTag(ZipkinTags.LocalComponent, ZipkinTags.LocalComponentValue);
        span.SetTag(ZipkinTags.HttpMethod, method);
        span.SetTag(ZipkinTags.HttpHost, request.Host);
        span.SetTag(ZipkinTags.HttpPath, path);
        span.SetTag(ZipkinTags.HttpProtocol, Protocol(context.Http.Request.Protocol));
        AddStaticTags(span);
        AddRequestTags(span, request.Headers);
        return new ZipkinRequestState(span, method, config.HttpSpanName == ZipkinConfig.MethodPathSpanName ? path : null);
    }

    public ZipkinRequestState ForStream(StreamContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var span = new ZipkinSpan(
            ZipkinSpan.Server,
            context.Log.StartedAtMilliseconds * MicrosecondsPerMillisecond,
            Sample(),
            NewTraceId(),
            TraceIds.NewSpanId(),
            null)
        {
            Ip = context.ClientIp?.ToString(),
            Port = context.Client?.Port,
        };
        span.SetTag(ZipkinTags.LocalComponent, ZipkinTags.LocalComponentValue);
        AddStaticTags(span);
        return new ZipkinRequestState(span, StreamSpanName, null);
    }

    private bool Sample() => Random.Shared.NextDouble() < config.SampleRatio;

    private byte[] NewTraceId() => RandomNumberGenerator.GetBytes(config.TraceidByteCount);

    private static string? Protocol(string protocol) => protocol switch
    {
        "" => null,
        Http10 => Http10Text,
        _ => protocol,
    };

    private void AddStaticTags(ZipkinSpan span)
    {
        foreach (var tag in config.StaticTags ?? [])
        {
            span.SetTag(tag.Name, tag.Value);
        }
    }

    private void AddRequestTags(ZipkinSpan span, IHeaderDictionary headers)
    {
        if (!headers.TryGetValue(config.TagsHeader, out var values))
        {
            return;
        }

        var tags = new Dictionary<string, string>(StringComparer.Ordinal);
        if (ZipkinRequestTags.Parse(values, tags) is { } error)
        {
            log.Warn(error);
        }

        foreach (var (name, value) in tags)
        {
            span.SetTag(name, value);
        }
    }
}
