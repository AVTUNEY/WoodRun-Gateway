using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using WoodRun.Schema;

namespace WoodRun.Admin.Arguments;

internal static class RequestArguments
{
    public static LuaTable Uri(HttpContext context, EntitySchema? schema)
    {
        ArgumentNullException.ThrowIfNull(context);
        var raw = RawArguments.Parse(context.Request.QueryString.Value);
        return ArgumentInference.Infer(ArgumentDecoder.Decode(raw, allowMaps: false), schema);
    }

    public static JsonObject Post(RequestBody body, EntitySchema? schema)
    {
        ArgumentNullException.ThrowIfNull(body);
        return body.Kind switch
        {
            RequestBodyKind.Json => body.Json as JsonObject ?? [],
            RequestBodyKind.Form => ArgumentInference.Infer(ArgumentDecoder.Decode(body.Fields, allowMaps: true), schema).ToJson() as JsonObject ?? [],
            _ => [],
        };
    }
}
