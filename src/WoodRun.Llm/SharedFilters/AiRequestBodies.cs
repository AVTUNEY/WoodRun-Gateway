using System.Text.Json.Nodes;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Requests;

namespace WoodRun.Llm.SharedFilters;

public static class AiRequestBodies
{
    public const int ClientBodyBufferSize = 8192;

    public static bool FitsLimit(byte[] raw, int maxRequestBodySize)
    {
        ArgumentNullException.ThrowIfNull(raw);
        return raw.Length <= ClientBodyBufferSize || raw.Length <= maxRequestBodySize;
    }

    public static async ValueTask<byte[]?> GetRawBodyAsync(PluginContext context, int maxRequestBodySize)
    {
        ArgumentNullException.ThrowIfNull(context);
        var raw = await context.Request.GetRawBodyAsync(context.Http.RequestAborted);
        return FitsLimit(raw, maxRequestBodySize) ? raw : null;
    }

    public static async ValueTask<RequestBody?> ReadAsync(string contentType, byte[] raw, int maxRequestBodySize)
    {
        if (!FitsLimit(raw, maxRequestBodySize))
        {
            return null;
        }

        return await RequestBodyReader.ReadAsync(contentType, new BufferedBody(raw).ReadAsync);
    }

    public static async ValueTask<JsonObject?> ParseAsync(string contentType, byte[] raw, int maxRequestBodySize) =>
        (await ReadAsync(contentType, raw, maxRequestBodySize))?.AsObject;

    private sealed class BufferedBody(byte[] raw)
    {
        public ValueTask<byte[]> ReadAsync() => ValueTask.FromResult(raw);
    }
}
