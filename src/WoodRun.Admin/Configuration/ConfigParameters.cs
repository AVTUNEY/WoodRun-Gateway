using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using WoodRun.Admin.Arguments;

namespace WoodRun.Admin.Configuration;

internal static class ConfigParameters
{
    public const string FormatVersion = "_format_version";
    public const string Config = "config";
    public const string FlattenErrors = "flatten_errors";
    public const string CheckHash = "check_hash";

    private const string CheckHashEnabled = "1";

    private static readonly HashSet<string> _truthyWords = new(StringComparer.Ordinal) { "true", "1", "on", "yes" };

    public static JsonObject Merge(HttpContext context, RequestBody body)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(body);
        var raw = RawArguments.Parse(context.Request.QueryString.Value);
        var parameters = ArgumentDecoder.Decode(raw, allowMaps: false).ToJson() as JsonObject ?? [];
        var fields = body.Kind switch
        {
            RequestBodyKind.Json => body.Json as JsonObject,
            RequestBodyKind.Form => ArgumentDecoder.Decode(body.Fields, allowMaps: true).ToJson() as JsonObject,
            _ => null,
        };
        foreach (var (name, value) in fields ?? [])
        {
            parameters[name] = value?.DeepClone();
        }

        return parameters;
    }

    public static bool IsTruthy(JsonNode? value) => value switch
    {
        JsonValue text when text.GetValueKind() == JsonValueKind.String => _truthyWords.Contains(text.GetValue<string>().ToLowerInvariant()),
        JsonValue flag when flag.GetValueKind() == JsonValueKind.True => true,
        JsonValue number when number.GetValueKind() == JsonValueKind.Number => number.GetValue<double>() == 1,
        _ => false,
    };

    public static bool IsCheckHash(JsonNode? value) => LuaText(value) == CheckHashEnabled;

    public static string? LuaText(JsonNode? value) => value switch
    {
        null => null,
        JsonValue text when text.GetValueKind() == JsonValueKind.String => text.GetValue<string>(),
        JsonValue number when number.GetValueKind() == JsonValueKind.Number => FormatNumber(number.GetValue<double>()),
        _ => value.ToJsonString(),
    };

    private static string FormatNumber(double number) =>
        Math.Floor(number) == number && Math.Abs(number) < 1e15
            ? ((long)number).ToString(CultureInfo.InvariantCulture)
            : number.ToString("R", CultureInfo.InvariantCulture);
}
