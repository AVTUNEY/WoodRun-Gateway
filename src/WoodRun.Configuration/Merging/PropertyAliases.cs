using WoodRun.Configuration.Properties;

namespace WoodRun.Configuration.Merging;

internal static class PropertyAliases
{
    public static void ApplyAliases(Dictionary<string, ConfigurationValue> userValues)
    {
        foreach (var (property, definition) in PropertyDefinitions.All)
        {
            if (definition.AliasOf is { } replacement && userValues.TryGetValue(property, out var value) && !userValues.ContainsKey(replacement))
            {
                userValues[replacement] = new StringValue(DynamicKeyRegistry.ToDirectiveText(value));
            }
        }
    }

    public static void ApplyDirectives(Dictionary<string, ConfigurationValue> userValues)
    {
        foreach (var (property, definition) in PropertyDefinitions.All)
        {
            if (definition.Directives.IsEmpty || !userValues.TryGetValue(property, out var value))
            {
                continue;
            }

            foreach (var directive in definition.Directives)
            {
                if (!userValues.TryGetValue(directive, out var existing) || existing is BooleanValue { Value: false })
                {
                    userValues[directive] = value is BooleanValue ? new StringValue(DynamicKeyRegistry.ToDirectiveText(value)) : value;
                }
            }
        }
    }

    public static IEnumerable<string> DeprecationWarnings(Dictionary<string, ConfigurationValue> userValues)
    {
        var deprecated = PropertyDefinitions.All
            .Where(entry => entry.Value.IsDeprecated && userValues.ContainsKey(entry.Key))
            .OrderBy(static entry => entry.Key, StringComparer.Ordinal);
        foreach (var (property, definition) in deprecated)
        {
            if (definition.DeprecatedValue is { } value)
            {
                yield return $"the configuration value '{value}' for configuration property '{property}' is deprecated";
            }

            yield return definition.DeprecatedReplacement is { } replacement
                ? $"the '{property}' configuration property is deprecated, use '{replacement}' instead"
                : $"the '{property}' configuration property is deprecated";
        }
    }
}
