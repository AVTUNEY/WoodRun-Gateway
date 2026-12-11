using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using WoodRun.Admin.Arguments;

namespace WoodRun.Admin.Schemas;

internal static class ValidationParameters
{
    public static async Task<JsonObject?> ReadOrRespondAsync(HttpContext context)
    {
        if (await WriteArguments.ReadBodyOrRespondAsync(context) is not { } body)
        {
            return null;
        }

        var parameters = Decoded(RawArguments.Parse(context.Request.QueryString.Value));
        var fromBody = body.Kind switch
        {
            RequestBodyKind.Json => body.Json as JsonObject ?? [],
            RequestBodyKind.Form => Decoded(body.Fields),
            _ => [],
        };
        foreach (var (name, value) in fromBody)
        {
            parameters[name] = value?.DeepClone();
        }

        return parameters;
    }

    private static JsonObject Decoded(IEnumerable<KeyValuePair<string, object>> fields) =>
        ArgumentDecoder.Decode(fields, allowMaps: true).ToJson() as JsonObject ?? [];
}
