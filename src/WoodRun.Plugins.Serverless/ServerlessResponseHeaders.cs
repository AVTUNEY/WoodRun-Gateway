using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Core.Lua;
using WoodRun.Pdk.Aws;

namespace WoodRun.Plugins.Serverless;

internal sealed class ServerlessResponseHeaders
{
    private const string ViaHeader = "Via";
    private const string ViaSeparator = ", ";

    private static readonly string[] _hopByHop = ["Connection", "Keep-Alive", "Proxy-Connection", "Upgrade", "Transfer-Encoding"];

    private readonly OrderedDictionary<string, JsonNode?> _values = new(StringComparer.Ordinal);

    public static ServerlessResponseHeaders From(HttpResponseMessage response) => From(AwsHttpResponse.ReadHeaders(response));

    public static ServerlessResponseHeaders From(IReadOnlyList<KeyValuePair<string, string[]>> received)
    {
        ArgumentNullException.ThrowIfNull(received);
        var headers = new ServerlessResponseHeaders();
        foreach (var (name, values) in received)
        {
            headers.AddReceived(name, values);
        }

        return headers;
    }

    public JsonNode? FindIgnoringCase(string name)
    {
        foreach (var (key, value) in _values)
        {
            if (string.Equals(key, name, StringComparison.OrdinalIgnoreCase))
            {
                return value;
            }
        }

        return null;
    }

    public JsonNode? FindExact(string name) => _values.GetValueOrDefault(name);

    public void RemoveIgnoringCase(string name)
    {
        foreach (var key in _values.Keys)
        {
            if (string.Equals(key, name, StringComparison.OrdinalIgnoreCase))
            {
                _values.Remove(key);
                return;
            }
        }
    }

    public void Set(string name, JsonNode? value) => _values[name] = value;

    public void RemoveHopByHop()
    {
        foreach (var name in _hopByHop)
        {
            RemoveIgnoringCase(name);
        }
    }

    public void AppendVia(string via, bool ignoreCase)
    {
        var existing = ignoreCase ? FindIgnoringCase(ViaHeader) : FindExact(ViaHeader);
        var value = existing is JsonValue text && text.GetValueKind() == JsonValueKind.String ? text.GetValue<string>() + ViaSeparator + via : via;
        if (ignoreCase)
        {
            RemoveIgnoringCase(ViaHeader);
        }

        _values[ViaHeader] = value;
    }

    public ServerlessResponseHeaders MergedWith(JsonObject? overrides)
    {
        var merged = new ServerlessResponseHeaders();
        foreach (var (name, value) in _values)
        {
            merged._values[name] = value?.DeepClone();
        }

        foreach (var (name, value) in overrides ?? [])
        {
            merged._values[name] = value?.DeepClone();
        }

        return merged;
    }

    public IReadOnlyList<KeyValuePair<string, string>> ToExitHeaders()
    {
        var final = new OrderedDictionary<string, KeyValuePair<string, string[]>>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, value) in _values)
        {
            final.Remove(name);
            var values = ServerlessHeaderValues.Normalize(name, value);
            if (values.Length > 0)
            {
                final[name] = new(name, values);
            }
        }

        var headers = new List<KeyValuePair<string, string>>();
        foreach (var (name, values) in final.Values)
        {
            foreach (var value in values)
            {
                headers.Add(new(name, value));
            }
        }

        return headers;
    }

    private void AddReceived(string name, string[] values)
    {
        if (values.Length == 1)
        {
            _values[name] = values[0];
            return;
        }

        var array = new JsonArray();
        foreach (var value in values)
        {
            array.Add((JsonNode?)JsonValue.Create(value));
        }

        _values[name] = array;
    }
}
