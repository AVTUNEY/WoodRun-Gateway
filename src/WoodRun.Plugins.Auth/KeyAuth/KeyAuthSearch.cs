using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Requests;

namespace WoodRun.Plugins.Auth.KeyAuth;

internal sealed record KeyAuthSearch(string? Key, bool Duplicate)
{
    private static readonly KeyAuthSearch _nothing = new(null, false);
    private static readonly KeyAuthSearch _duplicate = new(null, true);

    public static async ValueTask<KeyAuthSearch> FindAsync(PluginContext context, KeyAuthConfig config)
    {
        var query = config.KeyInQuery ? context.Request.GetQuery() : QueryArgs.Empty;
        ParsedBody? body = null;
        foreach (var name in config.KeyNames)
        {
            var value = config.KeyInHeader ? FromHeader(context, name) : LuaValue.Nil;
            if (value.IsNil && config.KeyInQuery)
            {
                value = FromQuery(query.Get(name));
            }

            if (value.IsNil && config.KeyInBody)
            {
                body ??= await BodyAsync(context);
                value = FromBody(body.Values[name]);
            }

            if (value.Text is { } key)
            {
                await HideAsync(context, config, name, body);
                return new KeyAuthSearch(key, false);
            }

            if (value.IsTable)
            {
                return _duplicate;
            }
        }

        return _nothing;
    }

    private static async ValueTask HideAsync(PluginContext context, KeyAuthConfig config, string name, ParsedBody? body)
    {
        if (!config.HideCredentials)
        {
            return;
        }

        context.ServiceRequest.ClearQueryArgument(name);
        context.ServiceRequest.ClearHeader(name);
        if (!config.KeyInBody)
        {
            return;
        }

        body ??= await BodyAsync(context);
        if (body.Parsed)
        {
            body.Values.Remove(name);
            context.ServiceRequest.SetBody(body.Values);
        }
    }

    private static LuaValue FromHeader(PluginContext context, string name) =>
        context.Request.GetHeaderValues(name) switch
        {
            { Count: 0 } => LuaValue.Nil,
            { Count: 1 } values => LuaValue.String(values[0]!),
            _ => LuaValue.Table,
        };

    private static LuaValue FromQuery(QueryValue value) =>
        value.IsMissing ? LuaValue.Nil
        : value.IsMultiple ? LuaValue.Table
        : value.Text is { } text ? LuaValue.String(text)
        : LuaValue.Other;

    private static LuaValue FromBody(JsonNode? node) => node switch
    {
        null => LuaValue.Nil,
        JsonObject or JsonArray => LuaValue.Table,
        JsonValue value when value.GetValueKind() == JsonValueKind.String => LuaValue.String(value.GetValue<string>()),
        JsonValue value when value.GetValueKind() == JsonValueKind.False => LuaValue.Nil,
        _ => LuaValue.Other,
    };

    private static async ValueTask<ParsedBody> BodyAsync(PluginContext context) =>
        (await context.Request.GetBodyAsync()).AsObject is { } values ? new ParsedBody(values, true) : new ParsedBody([], false);
}
