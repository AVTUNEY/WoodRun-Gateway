using System.Collections.Frozen;
using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Llm.Client;

namespace WoodRun.Plugins.Ai.AiResponseTransformer;

internal static class AiResponseTransformerHeaders
{
    private const string ContentEncoding = "Content-Encoding";
    private const string Gzip = "gzip";

    private static readonly FrozenSet<string> _dropped = FrozenSet.Create(StringComparer.OrdinalIgnoreCase, "Content-Length", ContentEncoding, "Transfer-Encoding", "Connection", "Keep-Alive");

    public static bool IsGzip(LlmHttpExchange exchange)
    {
        ArgumentNullException.ThrowIfNull(exchange);
        string? encoding = null;
        var count = 0;
        foreach (var (name, value) in exchange.Headers)
        {
            if (string.Equals(name, ContentEncoding, StringComparison.OrdinalIgnoreCase))
            {
                encoding = value;
                count++;
            }
        }

        return count == 1 && encoding == Gzip;
    }

    public static List<KeyValuePair<string, string>> FromUpstream(LlmHttpExchange exchange)
    {
        ArgumentNullException.ThrowIfNull(exchange);
        var headers = new List<KeyValuePair<string, string>>(exchange.Headers.Count);
        foreach (var header in exchange.Headers)
        {
            if (!_dropped.Contains(header.Key))
            {
                headers.Add(header);
            }
        }

        return headers;
    }

    public static void Override(List<KeyValuePair<string, string>> headers, JsonNode? overrides)
    {
        ArgumentNullException.ThrowIfNull(headers);
        if (overrides is not JsonObject table)
        {
            return;
        }

        foreach (var (name, value) in table)
        {
            for (var index = headers.Count - 1; index >= 0; index--)
            {
                if (string.Equals(headers[index].Key, name, StringComparison.OrdinalIgnoreCase))
                {
                    headers.RemoveAt(index);
                }
            }

            AddValues(headers, name, value);
        }
    }

    private static void AddValues(List<KeyValuePair<string, string>> headers, string name, JsonNode? value)
    {
        switch (value)
        {
            case JsonArray array:
                foreach (var item in array)
                {
                    AddValues(headers, name, item);
                }

                break;
            case JsonValue scalar when scalar.GetValueKind() == JsonValueKind.String:
                headers.Add(new(name, scalar.GetValue<string>()));
                break;
            case JsonValue scalar:
                headers.Add(new(name, scalar.ToJsonString()));
                break;
        }
    }
}
