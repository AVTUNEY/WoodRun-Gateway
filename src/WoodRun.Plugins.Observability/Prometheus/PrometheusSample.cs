using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Observability.Prometheus;

internal sealed record PrometheusSample(
    string Service,
    string Route,
    string Workspace,
    string Consumer,
    double? RequestSize,
    double? ResponseSize,
    double? RequestLatency,
    double? ProxyLatency,
    double? GatewayLatency)
{
    public static PrometheusSample? FromContext(PluginContext context, bool perConsumer)
    {
        if (context.Route is not { } route)
        {
            return null;
        }

        var log = context.Log;
        var service = context.Service is { } entity ? entity.Name ?? entity.Host : "";
        var consumer = perConsumer && context.Consumer is { } owner ? owner.Username ?? "" : "";
        return new PrometheusSample(service, route.Name ?? route.Id, log.WorkspaceName, consumer,
            log.RequestSize, log.ResponseSize, log.RequestMilliseconds, log.WaitingTime ?? -1, log.GatewayLatency);
    }

    public static PrometheusSample? FromMessage(JsonObject message, bool perConsumer)
    {
        if (message["route"] is not JsonObject route)
        {
            return null;
        }

        var service = message["service"] is JsonObject entity ? Text(entity, "name") ?? Text(entity, "host") ?? "" : "";
        var consumer = perConsumer && message["consumer"] is JsonObject owner ? Text(owner, "username") ?? "" : "";
        var latencies = message["latencies"] as JsonObject;
        return new PrometheusSample(service, Text(route, "name") ?? Text(route, "id") ?? "", Text(message, "workspace_name") ?? "", consumer,
            Number(message["request"]?["size"]), Number(message["response"]?["size"]),
            Number(latencies?["request"]), Number(latencies?["proxy"]), Number(latencies?["gateway"]));
    }

    private static double? Number(JsonNode? node) =>
        node is JsonValue value && value.GetValueKind() == JsonValueKind.Number
            ? double.Parse(value.ToJsonString(), System.Globalization.CultureInfo.InvariantCulture)
            : null;

    private static string? Text(JsonObject entity, string name) =>
        entity[name] is JsonValue value && value.GetValueKind() == JsonValueKind.String ? value.GetValue<string>() : null;
}
