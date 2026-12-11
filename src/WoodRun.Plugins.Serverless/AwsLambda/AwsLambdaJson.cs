using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Core.Lua;

namespace WoodRun.Plugins.Serverless.AwsLambda;

internal static class AwsLambdaJson
{
    private const int MaximumDepth = 1000;

    private static readonly JsonDocumentOptions _options = new() { MaxDepth = MaximumDepth };

    public static AwsLambdaDecoded Decode(ReadOnlyMemory<byte> utf8)
    {
        try
        {
            using var document = JsonDocument.Parse(utf8, _options);
            return AwsLambdaDecoded.Ok(Convert(document.RootElement));
        }
        catch (JsonException exception)
        {
            return AwsLambdaDecoded.Fail(exception.Message);
        }
    }

    public static string Encode(JsonNode? node, bool emptyArraysAsObjects) =>
        emptyArraysAsObjects
            ? CjsonText.Encode(node, escapeForwardSlash: false)
            : CjsonText.Encode(node, escapeForwardSlash: false, static _ => true);

    public static bool IsJsonContentType(string? contentType)
    {
        if (contentType is null)
        {
            return false;
        }

        var lower = contentType.ToLowerInvariant();
        var application = lower.IndexOf("application/", StringComparison.Ordinal);
        return application >= 0 && lower.IndexOf("json", application + "application/".Length, StringComparison.Ordinal) >= 0;
    }

    private static JsonNode? Convert(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Object => ConvertObject(element),
        JsonValueKind.Array => ConvertArray(element),
        JsonValueKind.String => JsonValue.Create(element.GetString()),
        JsonValueKind.Number => JsonValue.Create(Number(element)),
        JsonValueKind.True => JsonValue.Create(true),
        JsonValueKind.False => JsonValue.Create(false),
        _ => null,
    };

    private static JsonObject ConvertObject(JsonElement element)
    {
        var result = new JsonObject();
        foreach (var property in element.EnumerateObject())
        {
            result[property.Name] = Convert(property.Value);
        }

        return result;
    }

    private static JsonArray ConvertArray(JsonElement element)
    {
        var result = new JsonArray();
        foreach (var item in element.EnumerateArray())
        {
            result.Add(Convert(item));
        }

        return result;
    }

    private static double Number(JsonElement element) =>
        element.TryGetDouble(out var value) ? value : double.Parse(element.GetRawText(), NumberStyles.Float, CultureInfo.InvariantCulture);
}
