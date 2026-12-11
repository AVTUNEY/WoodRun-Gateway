using Microsoft.AspNetCore.Http;
using WoodRun.Pdk.Requests;

namespace WoodRun.Pdk.Tracing;

public readonly struct TraceHeaders(IHeaderDictionary headers, Action<string>? warn = null)
{
    public void Warn(string message) => warn?.Invoke(message);

    public bool Has(string name) => headers.ContainsKey(name);

    public string? Value(string name) => headers.TryGetValue(name, out var values) && values.Count == 1 ? values[0] : null;

    public bool IsMultiple(string name) => headers.TryGetValue(name, out var values) && values.Count > 1;

    public IReadOnlyList<string> All(string name)
    {
        if (!headers.TryGetValue(name, out var values))
        {
            return [];
        }

        var all = new List<string>(values.Count);
        foreach (var value in values)
        {
            all.Add(value ?? "");
        }

        return all;
    }

    public IReadOnlyList<KeyValuePair<string, string>>? Baggage(string prefix)
    {
        List<KeyValuePair<string, string>>? baggage = null;
        foreach (var header in headers)
        {
            if (header.Key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && header.Value.Count > 0)
            {
                var key = header.Key[prefix.Length..].ToLowerInvariant();
                (baggage ??= []).Add(new(key, UriDecoding.Unescape(header.Value[0] ?? "")));
            }
        }

        return baggage;
    }
}
