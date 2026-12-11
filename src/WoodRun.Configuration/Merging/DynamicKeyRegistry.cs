using WoodRun.Configuration.Parsing;
using WoodRun.Configuration.Properties;

namespace WoodRun.Configuration.Merging;

internal sealed class DynamicKeyRegistry
{
    private readonly SortedSet<string> _keys = new(StringComparer.Ordinal);

    public IEnumerable<string> Keys => _keys;

    public void Register(Dictionary<string, ConfigurationValue> source)
    {
        AddDirectiveKeys(source);
        foreach (var dynamicNamespace in DynamicKeyNamespaces.All)
        {
            AddPrefixedKeys(dynamicNamespace.Prefix, source);
        }
    }

    public static string ToDirectiveText(ConfigurationValue value) =>
        value is BooleanValue flag ? ValueParser.SwitchText(flag.Value) : value.ToDisplayString();

    private void AddDirectiveKeys(Dictionary<string, ConfigurationValue> source)
    {
        foreach (var (property, definition) in PropertyDefinitions.All)
        {
            if (definition.Directives.IsEmpty || !source.TryGetValue(property, out var value) || value is BooleanValue { Value: false })
            {
                continue;
            }

            var directiveValue = value is BooleanValue flag ? new StringValue(ValueParser.SwitchText(flag.Value)) : value;
            foreach (var directive in definition.Directives)
            {
                _keys.Add(directive);
                source[directive] = directiveValue;
            }
        }
    }

    private void AddPrefixedKeys(string prefix, Dictionary<string, ConfigurationValue> source)
    {
        foreach (var key in source.Keys.ToList())
        {
            if (key.Length > prefix.Length && key.StartsWith(prefix, StringComparison.Ordinal))
            {
                _keys.Add(key);
                source[key] = new StringValue(ToDirectiveText(source[key]));
            }
        }
    }
}
