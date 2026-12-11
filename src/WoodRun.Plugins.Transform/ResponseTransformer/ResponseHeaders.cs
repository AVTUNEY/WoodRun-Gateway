using Microsoft.Extensions.Primitives;
using WoodRun.Pdk.Context;
using WoodRun.Plugins.Transform.RequestTransformer;

namespace WoodRun.Plugins.Transform.ResponseTransformer;

internal static class ResponseHeaders
{
    public static void Apply(PluginContext context, ResponseTransformerConfig config)
    {
        var live = context.Http.Response.Headers;
        var snapshot = live.ToDictionary(static pair => pair.Key, static pair => pair.Value, StringComparer.OrdinalIgnoreCase);
        foreach (var (name, _) in Pairs(config.Remove.Headers))
        {
            live.Remove(name);
        }

        foreach (var (oldName, newName) in Pairs(config.Rename.Headers))
        {
            if (snapshot.TryGetValue(oldName, out var value) && newName is not null)
            {
                live[newName] = value;
                live.Remove(oldName);
            }
        }

        foreach (var (name, value) in Pairs(config.Replace.Headers))
        {
            if (snapshot.ContainsKey(name) && value is not null)
            {
                live[name] = value;
            }
        }

        foreach (var (name, value) in Pairs(config.Add.Headers))
        {
            if (!snapshot.ContainsKey(name) && value is not null)
            {
                live[name] = value;
            }
        }

        foreach (var (name, value) in Pairs(config.Append.Headers))
        {
            live[name] = StringValues.Concat(live[name], value);
        }

        if (config.TransformsBody && JsonMediaType.IsJson(snapshot.GetValueOrDefault("Content-Type").ToString()))
        {
            live.ContentLength = null;
        }
    }

    public static IEnumerable<(string Name, string? Value)> Pairs(IReadOnlyList<string> entries)
    {
        foreach (var entry in entries)
        {
            var (name, value) = TransformEntry.Split(entry);
            if (name is not null)
            {
                yield return (name, string.IsNullOrEmpty(value) ? null : value);
            }
        }
    }
}
