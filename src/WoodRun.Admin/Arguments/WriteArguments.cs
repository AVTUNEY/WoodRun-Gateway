using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using WoodRun.Admin.Entities;
using WoodRun.Admin.Http;
using WoodRun.Admin.Stores;

namespace WoodRun.Admin.Arguments;

internal static class WriteArguments
{
    private const string CannotParseJson = "Cannot parse JSON body";
    private const string TtlArgument = "ttl";

    public static async Task<WriteRequest?> ReadOrRespondAsync(HttpContext context, AdminEntity entity) =>
        await ReadBodyOrRespondAsync(context) is { } body ? await ToRequestOrRespondAsync(context, body, entity) : null;

    public static async Task<RequestBody?> ReadBodyOrRespondAsync(HttpContext context)
    {
        var body = await RequestBody.ReadAsync(context);
        if (body.Kind != RequestBodyKind.InvalidJson)
        {
            return body;
        }

        await AdminResponse.MessageAsync(context, StatusCodes.Status400BadRequest, CannotParseJson);
        return null;
    }

    public static async Task<WriteRequest?> ToRequestOrRespondAsync(HttpContext context, RequestBody body, AdminEntity entity)
    {
        if (Values(body, entity) is not { } values || !TryTakeTtl(values, entity, out var ttl))
        {
            await AdminResponse.UnexpectedAsync(context);
            return null;
        }

        return new WriteRequest(values, ttl);
    }

    private static JsonObject? Values(RequestBody body, AdminEntity entity) => body.Kind switch
    {
        RequestBodyKind.Json => body.Json switch
        {
            JsonObject json => json,
            JsonArray { Count: 0 } => [],
            _ => null,
        },
        RequestBodyKind.Form => RequestArguments.Post(body, entity.Schema),
        _ => [],
    };

    private static bool TryTakeTtl(JsonObject values, AdminEntity entity, out double? ttl)
    {
        ttl = null;
        if (!entity.Schema.Definition.Ttl || !values.TryGetPropertyValue(TtlArgument, out var node))
        {
            return true;
        }

        values.Remove(TtlArgument);
        ttl = Number(node);
        return ttl is not null;
    }

    private static double? Number(JsonNode? node) => node switch
    {
        JsonValue value when value.GetValueKind() == JsonValueKind.Number => double.Parse(value.ToJsonString(), CultureInfo.InvariantCulture),
        JsonValue value when value.TryGetValue<string>(out var text)
            && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) => parsed,
        _ => null,
    };
}
