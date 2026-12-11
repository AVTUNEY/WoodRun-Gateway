using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Core.Lua;

namespace WoodRun.Pdk.Requests;

public static class RequestBodyWriter
{
    public static (byte[] Body, string ContentType) Encode(JsonObject args, string mime)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(mime);
        var mediaType = mime.Split(';', 2)[0];
        return mediaType switch
        {
            RequestBodyReader.FormUrlEncoded => (Encoding.UTF8.GetBytes(FormArgs(args)), mime),
            RequestBodyReader.Json => (Encoding.UTF8.GetBytes(CjsonText.Encode(args, escapeForwardSlash: false, emptyArrayAsObject: false)), mime),
            RequestBodyReader.Multipart => Multipart(args, mime),
            _ => throw new InvalidOperationException("unsupported content type " + mime),
        };
    }

    public static string FormArgs(JsonObject args)
    {
        ArgumentNullException.ThrowIfNull(args);
        var pairs = new List<string>();
        foreach (var (name, value) in args)
        {
            var encoded = string.Join('&', Values(value).Select(item => item is null ? NginxEscape(name) : NginxEscape(name) + "=" + NginxEscape(item)));
            if (encoded.Length > 0)
            {
                pairs.Add(encoded);
            }
        }

        pairs.Sort(StringComparer.Ordinal);
        return string.Join('&', pairs);
    }

    private static IEnumerable<string?> Values(JsonNode? value) => value switch
    {
        JsonArray array => array.SelectMany(Values),
        JsonValue scalar when scalar.GetValueKind() == JsonValueKind.True => [null],
        JsonValue scalar when scalar.GetValueKind() == JsonValueKind.False => [],
        JsonValue scalar => [Text(scalar)],
        _ => [],
    };

    private static (byte[] Body, string ContentType) Multipart(JsonObject args, string mime)
    {
        var boundary = Boundary(mime) ?? Random.Shared.NextInt64(1, 10_000_000_000).ToString(CultureInfo.InvariantCulture);
        var output = new StringBuilder();
        foreach (var name in args.Select(static pair => pair.Key).Order(StringComparer.Ordinal))
        {
            var value = args[name] as JsonValue ?? throw new InvalidOperationException($"invalid value \"{name}\": expected string, number or boolean");
            output.Append("--").Append(boundary).Append("\r\n")
                .Append("Content-Disposition: form-data; name=\"").Append(name).Append("\"\r\n\r\n")
                .Append(Text(value)).Append("\r\n");
        }

        output.Append("--").Append(boundary).Append("--\r\n");
        return (Encoding.UTF8.GetBytes(output.ToString()), RequestBodyReader.Multipart + "; boundary=" + boundary);
    }

    private static string? Boundary(string mime)
    {
        var at = mime.IndexOf("boundary=", StringComparison.Ordinal);
        if (at < 0)
        {
            return null;
        }

        var start = at + "boundary=".Length;
        if (start < mime.Length && mime[start] == '"')
        {
            var end = mime.IndexOf('"', start + 1);
            return mime[(start + 1)..(end < 0 ? mime.Length : end)];
        }

        return mime[start..];
    }

    private static string Text(JsonValue value) => value.GetValueKind() switch
    {
        JsonValueKind.String => value.GetValue<string>(),
        JsonValueKind.Number => LuaNumberText.Format(double.Parse(value.ToJsonString(), CultureInfo.InvariantCulture)),
        JsonValueKind.True => "true",
        _ => "false",
    };

    private static string NginxEscape(string text)
    {
        var output = new StringBuilder(text.Length);
        foreach (var value in Encoding.UTF8.GetBytes(text))
        {
            if (char.IsAsciiLetterOrDigit((char)value) || value is (byte)'-' or (byte)'.' or (byte)'_' or (byte)'~')
            {
                output.Append((char)value);
                continue;
            }

            output.Append('%').Append(value.ToString("X2", CultureInfo.InvariantCulture));
        }

        return output.ToString();
    }
}
