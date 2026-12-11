using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;

namespace WoodRun.Pdk.Requests;

public static class RequestBodyReader
{
    public const string FormUrlEncoded = "application/x-www-form-urlencoded";
    public const string Json = "application/json";
    public const string Multipart = "multipart/form-data";

    public static async ValueTask<RequestBody> ReadAsync(string? contentType, Func<ValueTask<byte[]>> rawBody)
    {
        ArgumentNullException.ThrowIfNull(rawBody);
        if (contentType is null)
        {
            return new RequestBody(null, "missing content type", null);
        }

        var mediaType = contentType.Split(';', 2)[0].ToLowerInvariant();
        if (mediaType.StartsWith(FormUrlEncoded, StringComparison.Ordinal))
        {
            var form = QueryArgs.Parse(Encoding.UTF8.GetString(await rawBody()));
            return new RequestBody(LuaArgs.ToJson(form), null, FormUrlEncoded);
        }

        if (mediaType.StartsWith(Json, StringComparison.Ordinal))
        {
            return ParseJson(await rawBody());
        }

        if (mediaType.StartsWith(Multipart, StringComparison.Ordinal))
        {
            return await ParseMultipartAsync(contentType, await rawBody());
        }

        return new RequestBody(null, $"unsupported content type '{contentType}'", mediaType);
    }

    private static RequestBody ParseJson(byte[] body)
    {
        try
        {
            var parsed = JsonNode.Parse(body);
            return parsed is JsonObject or JsonArray
                ? new RequestBody(parsed, null, Json)
                : new RequestBody(null, "invalid json body", Json);
        }
        catch (JsonException)
        {
            return new RequestBody(null, "invalid json body", Json);
        }
    }

    private static async ValueTask<RequestBody> ParseMultipartAsync(string contentType, byte[] body)
    {
        if (!MediaTypeHeaderValue.TryParse(contentType, out var parsed) || HeaderUtilities.RemoveQuotes(parsed.Boundary).Value is not { Length: > 0 } boundary)
        {
            return new RequestBody(null, "unable to decode multipart body", Multipart);
        }

        var values = new JsonObject();
        var reader = new MultipartReader(boundary, new MemoryStream(body));
        try
        {
            while (await reader.ReadNextSectionAsync() is { } section)
            {
                if (ContentDispositionHeaderValue.TryParse(section.ContentDisposition, out var disposition) && HeaderUtilities.RemoveQuotes(disposition.Name).Value is { } name)
                {
                    using var text = new StreamReader(section.Body, Encoding.UTF8);
                    LuaArgs.Add(values, name, await text.ReadToEndAsync());
                }
            }
        }
        catch (IOException)
        {
            return new RequestBody(null, "unable to decode multipart body", Multipart);
        }

        return new RequestBody(values, null, Multipart);
    }
}
