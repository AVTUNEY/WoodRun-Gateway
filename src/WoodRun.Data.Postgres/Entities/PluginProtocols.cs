using System.Text.Json.Nodes;
using WoodRun.Data.Postgres.Dao;
using WoodRun.Schema.Errors;

namespace WoodRun.Data.Postgres.Entities;

internal sealed class PluginProtocols(IEntityDao routes)
{
    private const string ProtocolsField = "protocols";
    private const string ServiceField = "service";
    private const string RouteField = "route";
    private const int ReadBatchSize = 1000;
    private const string RouteMismatch = "must match the associated route's protocols";
    private const string ServiceMismatch = "must match the protocols of at least one route pointing to this Plugin's service";

    public async Task<DaoError?> CheckAsync(JsonObject plugin, CancellationToken cancellationToken)
    {
        if (plugin[ProtocolsField] is not JsonArray protocols)
        {
            return null;
        }

        if (plugin[RouteField] is JsonObject routeKey)
        {
            var route = (await routes.SelectAsync(routeKey, DaoOptions.Default, cancellationToken)).Value;
            return route is not null && !SharesProtocol(protocols, route) ? Violations.Of(ProtocolsField, RouteMismatch) : null;
        }

        if (plugin[ServiceField] is JsonObject serviceKey)
        {
            var (matches, error) = await ServiceRoutesMatchAsync(protocols, serviceKey, cancellationToken);
            return error ?? (matches ? null : Violations.Of(ProtocolsField, ServiceMismatch));
        }

        return null;
    }

    private async Task<(bool Matches, DaoError? Error)> ServiceRoutesMatchAsync(JsonArray protocols, JsonObject serviceKey, CancellationToken cancellationToken)
    {
        var sawRoute = false;
        string? offset = null;
        do
        {
            var page = await routes.PageAsync(ReadBatchSize, offset, DaoOptions.Default, cancellationToken, ServiceField, serviceKey);
            if (page.Error is { } error)
            {
                return (false, error);
            }

            foreach (var route in page.Value!.Entities)
            {
                sawRoute = true;
                if (SharesProtocol(protocols, route))
                {
                    return (true, null);
                }
            }

            offset = page.Value.Offset;
        }
        while (offset is not null);

        return (!sawRoute, null);
    }

    private static bool SharesProtocol(JsonArray protocols, JsonObject route)
    {
        if (route[ProtocolsField] is not JsonArray routeProtocols)
        {
            return false;
        }

        var available = routeProtocols.Select(static protocol => protocol?.ToString()).ToHashSet(StringComparer.Ordinal);
        return protocols.Any(protocol => available.Contains(protocol?.ToString()));
    }
}
