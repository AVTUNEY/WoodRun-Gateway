using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Connections.Features;
using Microsoft.AspNetCore.Http;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Requests;

namespace WoodRun.Pdk.Logging;

public static class LogSerializer
{
    private const string Redacted = "REDACTED";
    private const string DateHeader = "date";
    private const string ConnectionHeader = "connection";

    public static JsonObject Serialize(PluginContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var log = context.Log;
        var root = new JsonObject
        {
            ["request"] = Request(context, log),
            ["upstream_uri"] = log.UpstreamUri,
            ["upstream_status"] = log.UpstreamStatus,
            ["response"] = new JsonObject
            {
                ["status"] = context.Http.Response.StatusCode,
                ["headers"] = ResponseHeaders(context),
                ["size"] = log.ResponseSize,
            },
            ["latencies"] = new JsonObject
            {
                ["gateway"] = log.GatewayLatency,
                ["proxy"] = log.WaitingTime ?? -1,
                ["request"] = log.RequestMilliseconds,
                ["receive"] = log.ReceiveTime,
            },
        };
        Add(root, "tries", log.Tries is { } tries ? Tries(tries) : null);
        Add(root, "authenticated_entity", context.Credential is { } credential ? AuthenticatedEntity(credential) : null);
        Add(root, "route", Entity(context.Route is { } route ? context.Snapshot.Routes.FindJsonById(route.Id) : null));
        Add(root, "service", Entity(context.Service is { } service ? context.Snapshot.Services.FindJsonById(service.Id) : null));
        Add(root, "consumer", Entity(context.Consumer is { } consumer ? context.Snapshot.Consumers.FindJsonById(consumer.Id) : null));
        root["client_ip"] = context.ClientIp?.ToString();
        root["started_at"] = log.StartedAtMilliseconds;
        root["source"] = SourceName(context.ResponseSource);
        root["workspace"] = context.Snapshot.DefaultWorkspaceId;
        root["workspace_name"] = log.WorkspaceName;
        SerializeEdits.Apply(root, context.SerializeEdits);
        return root;
    }

    private static JsonObject Request(PluginContext context, RequestLog log)
    {
        var http = context.Http;
        var requestUri = http.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpRequestFeature>()?.RawTarget ?? "/";
        var port = log.ServerPort is { } serverPort ? ":" + serverPort : "";
        var request = new JsonObject
        {
            ["id"] = context.RequestId,
            ["uri"] = requestUri,
            ["url"] = http.Request.Scheme + "://" + context.Request.Host.ToLowerInvariant() + port + requestUri,
            ["querystring"] = LuaArgs.ToJson(context.Request.GetQuery()),
            ["method"] = http.Request.Method,
            ["headers"] = Headers(http.Request.Headers, redact: true),
            ["size"] = log.RequestSize,
        };
        if (http.Features.Get<ITlsHandshakeFeature>() is { } tls)
        {
            request["tls"] = new JsonObject { ["version"] = Tls(tls.Protocol), ["cipher"] = tls.NegotiatedCipherSuite is { } cipher ? OpenSslCipherNames.From(cipher.ToString()) : null, ["client_verify"] = "NONE" };
        }

        return request;
    }

    private static JsonObject Headers(IHeaderDictionary headers, bool redact)
    {
        var result = new JsonObject();
        foreach (var (name, values) in headers)
        {
            var lower = name.ToLowerInvariant();
            foreach (var value in values)
            {
                LuaArgs.Add(result, lower, value);
            }

            if (redact && lower is "authorization" or "proxy-authorization")
            {
                result[lower] = Redacted;
            }
        }

        return result;
    }

    internal static JsonArray Tries(IReadOnlyList<UpstreamTry> tries) =>
        [.. tries.Select(static attempt =>
        {
            var entry = new JsonObject
            {
                ["ip"] = attempt.Ip,
                ["port"] = attempt.Port,
                ["balancer_start"] = attempt.BalancerStart,
                ["balancer_latency"] = attempt.BalancerLatency,
                ["balancer_start_ns"] = attempt.BalancerStartNanoseconds,
                ["balancer_latency_ns"] = attempt.BalancerLatencyNanoseconds,
            };
            Add(entry, "state", attempt.State);
            Add(entry, "code", attempt.Code);
            return (JsonNode)entry;
        })];

    internal static JsonObject AuthenticatedEntity(Credential credential)
    {
        var entity = new JsonObject { ["id"] = credential.Id };
        if (credential.Json.TryGetProperty("consumer_id", out var consumerId) && consumerId.ValueKind == JsonValueKind.String)
        {
            entity["consumer_id"] = consumerId.GetString();
        }

        return entity;
    }

    private static JsonObject ResponseHeaders(PluginContext context)
    {
        var headers = Headers(context.Http.Response.Headers, redact: false);
        headers.Remove(DateHeader);
        if (!headers.ContainsKey(ConnectionHeader) && !Microsoft.AspNetCore.Http.HttpProtocol.IsHttp2(context.Http.Request.Protocol))
        {
            headers[ConnectionHeader] = context.Request.GetHeader("Connection") is { } connection && connection.Equals("close", StringComparison.OrdinalIgnoreCase) ? "close" : "keep-alive";
        }

        return headers;
    }

    private static string SourceName(string source) => source == Context.ResponseSource.Service ? "upstream" : "gateway";

    internal static JsonNode? Entity(JsonElement? entity) => entity is { } value ? WithoutNulls(JsonNode.Parse(value.GetRawText())) : null;

    private static JsonNode? WithoutNulls(JsonNode? node)
    {
        if (node is JsonObject table)
        {
            foreach (var key in table.Where(static pair => pair.Value is null).Select(static pair => pair.Key).ToList())
            {
                table.Remove(key);
            }

            foreach (var child in table.Select(static pair => pair.Value).ToList())
            {
                WithoutNulls(child);
            }
        }

        if (node is JsonArray array)
        {
            foreach (var child in array)
            {
                WithoutNulls(child);
            }
        }

        return node;
    }

    internal static string Tls(System.Security.Authentication.SslProtocols protocol) => protocol switch
    {
        System.Security.Authentication.SslProtocols.Tls13 => "TLSv1.3",
        System.Security.Authentication.SslProtocols.Tls12 => "TLSv1.2",
        _ => protocol.ToString(),
    };

    internal static void Add(JsonObject target, string name, JsonNode? value)
    {
        if (value is not null)
        {
            target[name] = value;
        }
    }
}
