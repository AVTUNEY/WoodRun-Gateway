using Microsoft.Extensions.Primitives;
using WoodRun.Pdk.Context;

namespace WoodRun.Pdk.Requests;

public readonly struct ServiceRequest(PluginContext context)
{
    private const string HostHeader = "Host";
    private const string TransferEncodingHeader = "Transfer-Encoding";
    private const string ContentTypeHeader = "Content-Type";
    private const int MaximumPort = 65535;

    public string? Scheme => context.Overrides.Scheme;

    public string? UpstreamHost => context.Overrides.Host;

    public string? TargetHost => context.Overrides.TargetHost;

    public int TargetPort => context.Overrides.TargetPort;

    public void SetHeader(string name, string value)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (string.Equals(name, HostHeader, StringComparison.OrdinalIgnoreCase))
        {
            context.Overrides.Host = value;
        }

        context.Http.Request.Headers[name] = value;
    }

    public void AddHeader(string name, string value)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (string.Equals(name, HostHeader, StringComparison.OrdinalIgnoreCase))
        {
            context.Overrides.Host = value;
        }

        var headers = context.Http.Request.Headers;
        headers[name] = StringValues.Concat(headers[name], value);
    }

    public void ClearHeader(string name) => context.Http.Request.Headers.Remove(name);

    public void SetPath(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (!path.StartsWith('/'))
        {
            throw new ArgumentException("path must start with /", nameof(path));
        }

        context.Overrides.Path = path;
    }

    public void SetRawQuery(string query)
    {
        ArgumentNullException.ThrowIfNull(query);
        context.Overrides.Query = query;
    }

    public void ClearQueryArgument(string name)
    {
        var query = context.Request.RawQuery;
        if (query.Length > 0)
        {
            context.Overrides.Query = SearchParams.Remove(query, name).Replace("+", "%20", StringComparison.Ordinal);
        }
    }

    public void SetMethod(string method) => context.Http.Request.Method = method;

    public void SetScheme(string scheme) => context.Overrides.Scheme = scheme;

    public void SetTarget(string host, int port)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentOutOfRangeException.ThrowIfNegative(port);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(port, MaximumPort);
        context.Overrides.TargetHost = host;
        context.Overrides.TargetPort = port;
        context.Overrides.Host = host;
    }

    public void EnableBuffering() => context.IsBufferedProxying = true;

    public bool SetBody(System.Text.Json.Nodes.JsonObject args, string? mime = null)
    {
        mime ??= context.Request.GetHeader(ContentTypeHeader);
        if (mime is null)
        {
            return false;
        }

        var (body, contentType) = RequestBodyWriter.Encode(args, mime);
        SetRawBody(body);
        context.Http.Request.Headers[ContentTypeHeader] = contentType;
        return true;
    }

    public void SetRawBody(byte[] body)
    {
        ArgumentNullException.ThrowIfNull(body);
        var request = context.Http.Request;
        request.Body = new MemoryStream(body, writable: false);
        request.Headers.Remove(TransferEncodingHeader);
        request.ContentLength = body.Length;
        context.Http.Features.Set<Microsoft.AspNetCore.Http.Features.IHttpRequestBodyDetectionFeature>(ReplacedRequestBody.Instance);
    }
}
