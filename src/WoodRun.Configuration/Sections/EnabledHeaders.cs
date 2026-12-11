using System.Collections.Frozen;
using System.Collections.Immutable;
using WoodRun.Configuration.Properties;

namespace WoodRun.Configuration;

public sealed record EnabledHeaders(IReadOnlySet<string> Downstream, IReadOnlySet<string> Upstream)
{
    private const string Off = "off";

    public bool IsEnabled(string headerName) => Downstream.Contains(headerName);

    public bool IsEnabledUpstream(string headerName) => Upstream.Contains(headerName);

    internal static EnabledHeaders From(ImmutableArray<string> headers, ImmutableArray<string> upstreamHeaders)
    {
        var downstream = Resolve(headers, HeaderNames.Downstream);
        if (downstream.Contains(HeaderNames.ServerTokens))
        {
            downstream.UnionWith([HeaderNames.Via, HeaderNames.Server]);
        }

        if (downstream.Contains(HeaderNames.LatencyTokens))
        {
            downstream.UnionWith([HeaderNames.ProxyLatency, HeaderNames.ResponseLatency, HeaderNames.AdminLatency, HeaderNames.UpstreamLatency]);
        }

        return new EnabledHeaders(
            downstream.ToFrozenSet(StringComparer.Ordinal),
            Resolve(upstreamHeaders, HeaderNames.Upstream).ToFrozenSet(StringComparer.Ordinal));
    }

    private static HashSet<string> Resolve(ImmutableArray<string> tokens, FrozenDictionary<string, string> known)
    {
        var enabled = new HashSet<string>(StringComparer.Ordinal);
        if (tokens.IsEmpty || tokens[0] == Off)
        {
            return enabled;
        }

        foreach (var token in tokens)
        {
            if (token != Off && known.TryGetValue(token.ToLowerInvariant(), out var name))
            {
                enabled.Add(name);
            }
        }

        return enabled;
    }
}
