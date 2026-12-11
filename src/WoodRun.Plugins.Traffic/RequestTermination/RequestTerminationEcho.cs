using System.Text;
using System.Text.Json.Nodes;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;
using WoodRun.Pdk.Requests;

namespace WoodRun.Plugins.Traffic.RequestTermination;

internal static class RequestTerminationEcho
{
    public static async ValueTask<JsonObject> BuildAsync(PluginContext context, string? message, PluginServices services)
    {
        var echo = new JsonObject();
        if (message is not null)
        {
            echo["message"] = message;
        }

        echo["gateway"] = new JsonObject
        {
            ["node_id"] = services.NodeId,
            ["worker_pid"] = Environment.ProcessId,
            ["hostname"] = services.Hostname,
        };
        echo["request"] = await RequestAsync(context);
        AddEntity(echo, "matched_route", context.Route is { } route ? context.Snapshot.Routes.FindJsonById(route.Id) : null);
        AddEntity(echo, "matched_service", context.Service is { } service ? context.Snapshot.Services.FindJsonById(service.Id) : null);
        return echo;
    }

    private static async ValueTask<JsonObject> RequestAsync(PluginContext context)
    {
        var request = context.Request;
        var raw = await request.GetRawBodyAsync();
        var body = await request.GetBodyAsync();
        var result = new JsonObject
        {
            ["scheme"] = request.Scheme,
            ["host"] = request.Host.ToLowerInvariant(),
            ["port"] = request.Port,
            ["headers"] = Headers(request),
            ["query"] = LuaArgs.ToJson(request.GetQuery()),
        };
        if (body.Value is { } parsed)
        {
            result["body"] = parsed;
        }

        result["raw_body"] = Encoding.UTF8.GetString(raw);
        result["method"] = request.Method;
        result["path"] = request.Path;
        result["uri_captures"] = Captures(context.UriCaptures);
        return result;
    }

    private static JsonObject Headers(ClientRequest request)
    {
        var headers = new JsonObject();
        foreach (var (name, values) in request.Headers)
        {
            foreach (var value in values)
            {
                LuaArgs.Add(headers, name.ToLowerInvariant(), value);
            }
        }

        return headers;
    }

    private static JsonObject Captures(IReadOnlyDictionary<string, string>? captures)
    {
        var named = new JsonObject();
        var unnamed = new JsonObject();
        foreach (var (key, value) in captures ?? new Dictionary<string, string>())
        {
            var target = key.All(char.IsAsciiDigit) ? unnamed : named;
            target[key] = value;
        }

        return new JsonObject { ["named"] = named, ["unnamed"] = unnamed };
    }

    private static void AddEntity(JsonObject echo, string name, System.Text.Json.JsonElement? entity)
    {
        if (entity is { } value)
        {
            echo[name] = JsonNode.Parse(value.GetRawText());
        }
    }
}
