using WoodRun.Core;
using WoodRun.Core.Entities;
using WoodRun.Core.Tools;
using WoodRun.Router.Atc;
using WoodRun.Router.Atc.Runtime;
using WoodRun.Router.Atc.Semantics;
using WoodRun.Router.Transform;

namespace WoodRun.Router.Snapshot;

public sealed class RouterSnapshot
{
    public const int DefaultCacheSize = 5000;

    private readonly AtcRouter _router = new(AtcSchema.Http);
    private readonly Dictionary<string, RouteBinding> _bindings = new(StringComparer.Ordinal);
    private readonly MatchCache _cache;
    private readonly List<string> _errors = [];

    private RouterSnapshot(int cacheSize) => _cache = new MatchCache(cacheSize);

    public IReadOnlyList<string> Errors => _errors;

    public IReadOnlyList<string> Fields { get; private set; } = [];

    public static RouterSnapshot Build(IEnumerable<RouteBinding> bindings, RouterFlavor flavor, int cacheSize = DefaultCacheSize)
    {
        ArgumentNullException.ThrowIfNull(bindings);
        var snapshot = new RouterSnapshot(cacheSize);
        foreach (var binding in bindings.Where(static binding => IsHttpRoute(binding.Route)))
        {
            snapshot.Add(binding, flavor);
        }

        snapshot.Fields = [.. snapshot._router.Matchers.SelectMany(static matcher => matcher.Fields).Distinct(StringComparer.Ordinal)];
        return snapshot;
    }

    public RouteMatch? Select(RouteRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return Select(request, new RequestFields(request));
    }

    private RouteMatch? Select(RouteRequest request, RequestFields fields)
    {
        var context = new AtcContext();
        fields.Fill(Fields, context);
        if (_router.Execute(context) is not { } match)
        {
            return null;
        }

        var binding = _bindings[match.Id];
        var route = binding.Route;
        var prefix = route.StripPath && match.Matches.TryGetValue(AtcFields.Path, out var matched) ? matched : null;
        var captures = match.Captures.Count >= 2 ? new Dictionary<string, string>(match.Captures, StringComparer.Ordinal) : null;
        return new RouteMatch(route, binding.Service, prefix, captures, UpstreamUrlOf(binding.Service), ServiceProtocol(binding.Service), route.PreserveHost ? request.Host : null);
    }

    public RouteMatch? Execute(RouteRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var path = NormalizedPath(request.Uri);
        var normalized = ReferenceEquals(path, request.Uri) ? request : request with { Uri = path };
        var fields = new RequestFields(normalized);
        var key = fields.CacheKey(Fields);
        if (!_cache.TryGet(key, out var match))
        {
            match = Select(normalized, fields);
            _cache.Set(key, match);
        }
        else if (match is { Route.PreserveHost: true })
        {
            match = match with { UpstreamHost = request.Host };
        }

        return match is null ? null : match with
        {
            UpstreamUri = UpstreamUris.ForRequest(normalized.Uri, match.Prefix, match.UpstreamUrl.Path, match.Route.StripPath),
        };
    }

    public static string NormalizedPath(string requestUri)
    {
        ArgumentNullException.ThrowIfNull(requestUri);
        var query = requestUri.Length > 1 ? requestUri.IndexOf('?', 1) : -1;
        return UriNormalizer.Normalize(query < 0 ? requestUri : requestUri[..query], mergeSlashes: true);
    }

    private void Add(RouteBinding binding, RouterFlavor flavor)
    {
        foreach (var split in PathGroups.Split(RouteMatchFields.From(binding.Route)))
        {
            var error = _router.AddMatcher(RoutePriority.Of(split), split.Id, RouteExpressions.ForFlavor(split, flavor));
            if (error is not null)
            {
                _errors.Add($"could not add route: {split.Id}, err: {error}");
                continue;
            }

            _bindings[split.Id] = binding;
        }
    }

    private static bool IsHttpRoute(Route route) =>
        route.Protocols.Any(static protocol => protocol is Protocol.Http or Protocol.Https or Protocol.Grpc or Protocol.Grpcs);

    private static string? ServiceProtocol(Service? service) => service is null ? null : ProtocolNames.Of(service.Protocol);

    private static UpstreamUrl UpstreamUrlOf(Service? service)
    {
        if (service is null)
        {
            return new UpstreamUrl(HostAddresses.GetHostnameType(""), null, null, null);
        }

        var isHttp = service.Protocol is Protocol.Http or Protocol.Https or Protocol.Grpc or Protocol.Grpcs;
        return new UpstreamUrl(HostAddresses.GetHostnameType(service.Host), service.Host, service.Port, isHttp ? service.Path ?? "/" : null);
    }
}
