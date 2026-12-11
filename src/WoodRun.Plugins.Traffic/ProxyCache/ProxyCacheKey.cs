using System.Security.Cryptography;
using System.Text;
using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Traffic.ProxyCache;

internal static class ProxyCacheKey
{
    public static string Build(PluginContext context, ProxyCacheConfig config)
    {
        var consumerId = context.Client.Consumer?.Id;
        var routeId = context.Route?.Id;
        var prefix = consumerId is not null && routeId is not null ? consumerId + ":" + routeId : routeId ?? "default";
        var uri = RequestLine(context);
        if (config.IgnoreUriCase == true)
        {
            uri = uri.ToLowerInvariant();
        }

        var text = string.Join('|', prefix, context.Request.Method, uri, Params(context, config), Headers(context, config));
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }

    private static string RequestLine(PluginContext context)
    {
        var target = context.Http.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpRequestFeature>()?.RawTarget ?? "/";
        var protocol = context.Http.Request.Protocol == "HTTP/2" ? "HTTP/2.0" : context.Http.Request.Protocol;
        var line = context.Request.Method + " " + target + " " + protocol;
        var query = line.IndexOf('?', StringComparison.Ordinal);
        return query < 0 ? line : line[..query];
    }

    private static string Params(PluginContext context, ProxyCacheConfig config)
    {
        var query = context.Request.GetQuery();
        var fields = config.VaryQueryParams is { Count: > 0 } vary
            ? vary
            : [.. query.Arguments.Select(static argument => argument.Name).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];
        return Generate(fields, name => query.Get(name).Values.Count switch
        {
            0 => null,
            1 => query.Get(name).Values[0] is { } text ? [text] : [],
            _ => [.. query.Get(name).Values.Select(static value => value ?? "true").Order(StringComparer.Ordinal)],
        });
    }

    private static string Headers(PluginContext context, ProxyCacheConfig config)
    {
        if (config.VaryHeaders is not { Count: > 0 } vary)
        {
            return "";
        }

        return Generate(vary, name => context.Request.GetHeaderValues(name) is { Count: > 0 } values
            ? [.. values.Select(static value => value ?? "").Order(StringComparer.Ordinal)]
            : null);
    }

    private static string Generate(IEnumerable<string> fields, Func<string, IReadOnlyList<string>?> lookup)
    {
        var parts = new List<string>();
        foreach (var field in fields)
        {
            switch (lookup(field))
            {
                case null:
                    break;
                case { Count: 0 }:
                    parts.Add(field);
                    break;
                case var values:
                    parts.Add(field + "=" + string.Join(',', values));
                    break;
            }
        }

        return string.Join(':', parts);
    }
}
