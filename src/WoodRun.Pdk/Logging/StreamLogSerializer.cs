using System.Text.Json.Nodes;
using WoodRun.Pdk.Streams;

namespace WoodRun.Pdk.Logging;

public static class StreamLogSerializer
{
    private const string ClientVerifyNone = "NONE";

    public static JsonObject Serialize(StreamContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var log = context.Log;
        var session = new JsonObject
        {
            ["received"] = log.ClientReceived,
            ["sent"] = log.ClientSent,
            ["status"] = context.Status,
        };
        if (log.ServerPortKnown)
        {
            session["server_port"] = context.ServerPort;
        }

        if (log.TlsVersion is { } version)
        {
            session["tls"] = new JsonObject { ["version"] = version, ["cipher"] = log.TlsCipher, ["client_verify"] = ClientVerifyNone };
        }

        var root = new JsonObject
        {
            ["session"] = session,
            ["upstream"] = Upstream(log),
            ["latencies"] = new JsonObject { ["gateway"] = log.GatewayLatency, ["session"] = log.SessionMilliseconds },
        };
        LogSerializer.Add(root, "tries", log.Tries is { } tries ? LogSerializer.Tries(tries) : null);
        LogSerializer.Add(root, "authenticated_entity", context.Credential is { } credential ? LogSerializer.AuthenticatedEntity(credential) : null);
        LogSerializer.Add(root, "route", LogSerializer.Entity(context.Route is { } route ? context.Snapshot.Routes.FindJsonById(route.Id) : null));
        LogSerializer.Add(root, "service", LogSerializer.Entity(context.Service is { } service ? context.Snapshot.Services.FindJsonById(service.Id) : null));
        LogSerializer.Add(root, "consumer", LogSerializer.Entity(context.Consumer is { } consumer ? context.Snapshot.Consumers.FindJsonById(consumer.Id) : null));
        root["client_ip"] = context.ClientIp?.ToString();
        root["started_at"] = log.StartedAtMilliseconds;
        if (log.RouteMatched)
        {
            root["workspace"] = context.Snapshot.DefaultWorkspaceId;
            root["workspace_name"] = log.WorkspaceName;
        }

        SerializeEdits.Apply(root, context.SerializeEdits);
        return root;
    }

    private static JsonObject Upstream(StreamLog log) => log.UpstreamAttempts == 0
        ? []
        : new JsonObject
        {
            ["received"] = PerAttempt(log, log.UpstreamReceived),
            ["sent"] = PerAttempt(log, log.UpstreamSent),
        };

    private static JsonNode PerAttempt(StreamLog log, long connectedValue)
    {
        if (log.UpstreamAttempts == 1)
        {
            return log.UpstreamConnected ? connectedValue : 0;
        }

        var values = Enumerable.Repeat("0", log.UpstreamConnected ? log.UpstreamAttempts - 1 : log.UpstreamAttempts).ToList();
        if (log.UpstreamConnected)
        {
            values.Add(connectedValue.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        return string.Join(", ", values);
    }
}
