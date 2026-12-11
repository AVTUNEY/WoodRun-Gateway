using WoodRun.Core;
using WoodRun.Core.Entities;
using WoodRun.Core.Tools;
using WoodRun.Router.Atc;
using WoodRun.Router.Atc.Runtime;
using WoodRun.Router.Atc.Semantics;
using WoodRun.Router.Transform;

namespace WoodRun.Router.Snapshot;

public sealed class StreamRouterSnapshot
{
    public const string TcpScheme = "tcp";
    public const string TlsScheme = "tls";
    public const string UdpScheme = "udp";

    private const string NoUri = "/";

    private readonly AtcRouter _router = new(AtcSchema.Stream);
    private readonly Dictionary<string, RouteBinding> _bindings = new(StringComparer.Ordinal);
    private readonly MatchCache _cache;
    private readonly List<string> _errors = [];

    private StreamRouterSnapshot(int cacheSize) => _cache = new MatchCache(cacheSize);

    public static StreamRouterSnapshot Empty { get; } = new(1);

    public IReadOnlyList<string> Errors => _errors;

    public IReadOnlyList<string> Fields { get; private set; } = [];

    public bool IsEmpty => _bindings.Count == 0;

    public static StreamRouterSnapshot Build(IEnumerable<RouteBinding> bindings, RouterFlavor flavor, int cacheSize = RouterSnapshot.DefaultCacheSize)
    {
        ArgumentNullException.ThrowIfNull(bindings);
        var snapshot = new StreamRouterSnapshot(cacheSize);
        foreach (var binding in bindings.Where(static binding => IsStreamRoute(binding.Route)))
        {
            snapshot.Add(binding, flavor);
        }

        snapshot.Fields = [.. snapshot._router.Matchers.SelectMany(static matcher => matcher.Fields).Distinct(StringComparer.Ordinal)];
        return snapshot;
    }

    public static string SchemeFor(bool udp, string? sni) => udp ? UdpScheme : sni is null ? TcpScheme : TlsScheme;

    public RouteMatch? Execute(RouteRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var fields = new RequestFields(request);
        var key = fields.CacheKey(Fields);
        if (_cache.TryGet(key, out var cached))
        {
            return cached;
        }

        var match = Select(request, fields);
        _cache.Set(key, match);
        return match;
    }

    public static RouteRequest Request(string scheme, System.Net.IPEndPoint? source, System.Net.IPAddress? destinationIp, int destinationPort, string? sni) => new()
    {
        Uri = NoUri,
        Scheme = scheme,
        SourceIp = source?.Address,
        SourcePort = source?.Port,
        DestinationIp = destinationIp,
        DestinationPort = destinationPort,
        Sni = sni,
    };

    private RouteMatch? Select(RouteRequest request, RequestFields fields)
    {
        var context = new AtcContext();
        fields.Fill(Fields, context);
        if (_router.Execute(context) is not { } match)
        {
            return null;
        }

        var binding = _bindings[match.Id];
        var service = binding.Service;
        var upstream = service is null
            ? new UpstreamUrl(HostAddresses.GetHostnameType(""), null, null, null)
            : new UpstreamUrl(HostAddresses.GetHostnameType(service.Host), service.Host, service.Port, null);
        var scheme = service is null ? null : ProtocolNames.Of(service.Protocol);
        return new RouteMatch(binding.Route, service, null, null, upstream, scheme, binding.Route.PreserveHost ? request.Sni : null);
    }

    private void Add(RouteBinding binding, RouterFlavor flavor)
    {
        var fields = RouteMatchFields.From(binding.Route);
        var error = _router.AddMatcher(RoutePriority.Of(fields), fields.Id, RouteExpressions.ForFlavor(fields, flavor));
        if (error is not null)
        {
            _errors.Add($"could not add route: {fields.Id}, err: {error}");
            return;
        }

        _bindings[fields.Id] = binding;
    }

    private static bool IsStreamRoute(Route route) =>
        route.Protocols.Any(static protocol => protocol is Protocol.Tcp or Protocol.Tls or Protocol.Udp or Protocol.TlsPassthrough);
}
