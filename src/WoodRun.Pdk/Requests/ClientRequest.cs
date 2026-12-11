using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Primitives;
using WoodRun.Pdk.Context;

namespace WoodRun.Pdk.Requests;

public readonly struct ClientRequest(PluginContext context)
{
    private const string ContentTypeHeader = "Content-Type";

    private HttpRequest Http => context.Http.Request;

    public string Method => Http.Method;

    public IHeaderDictionary Headers => Http.Headers;

    public string Scheme => Http.Scheme;

    public string Host => Http.Host.Host;

    public int Port => context.Http.Connection.LocalPort;

    public string? GetHeader(string name) =>
        Http.Headers.TryGetValue(name, out var values) && values.Count > 0 ? values[0] : null;

    public StringValues GetHeaderValues(string name) =>
        Http.Headers.TryGetValue(name, out var values) ? values : StringValues.Empty;

    public string Path => WoodRun.Core.Tools.UriNormalizer.Normalize(RawPath, mergeSlashes: true);

    public string RawPath
    {
        get
        {
            var target = RawTarget;
            var query = target.IndexOf('?', StringComparison.Ordinal);
            return query < 0 ? target : target[..query];
        }
    }

    public string RawQuery
    {
        get
        {
            if (context.Overrides.Query is { } changed)
            {
                return changed;
            }

            var target = RawTarget;
            var query = target.IndexOf('?', StringComparison.Ordinal);
            return query < 0 ? "" : target[(query + 1)..];
        }
    }

    private string RawTarget => context.Http.Features.Get<IHttpRequestFeature>()?.RawTarget ?? Http.Path.Value ?? "/";

    public QueryArgs GetQuery(int maximum = QueryArgs.DefaultMaximum) => QueryArgs.Parse(RawQuery, maximum);

    public QueryValue GetQueryArgument(string name) => GetQuery().Get(name);

    public ValueTask<RequestBody> GetBodyAsync()
    {
        var request = this;
        return RequestBodyReader.ReadAsync(GetHeader(ContentTypeHeader), () => request.GetRawBodyAsync());
    }

    public async ValueTask<byte[]> GetRawBodyAsync(CancellationToken cancellationToken = default)
    {
        var request = Http;
        request.EnableBuffering();
        request.Body.Position = 0;
        using var buffer = new MemoryStream();
        await request.Body.CopyToAsync(buffer, cancellationToken);
        request.Body.Position = 0;
        return buffer.ToArray();
    }
}
