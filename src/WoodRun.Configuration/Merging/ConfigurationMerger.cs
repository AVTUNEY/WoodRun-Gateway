using System.Collections.Frozen;
using WoodRun.Configuration.Building;
using WoodRun.Configuration.Defaults;
using WoodRun.Configuration.Properties;

namespace WoodRun.Configuration.Merging;

internal static class ConfigurationMerger
{
    public static MergeResult Merge(
        IReadOnlyDictionary<string, string> fileValues,
        EnvironmentOverrides environment,
        IReadOnlyDictionary<string, ConfigurationValue> overrides)
    {
        var defaults = DefaultConfiguration.Values.ToDictionary(static entry => entry.Key, static entry => (ConfigurationValue)new StringValue(entry.Value), StringComparer.Ordinal);
        var file = fileValues.ToDictionary(static entry => entry.Key, static entry => (ConfigurationValue)new StringValue(entry.Value), StringComparer.Ordinal);
        var custom = new Dictionary<string, ConfigurationValue>(overrides, StringComparer.Ordinal);
        var environmentKeys = environment.PropertyNames.Distinct().ToDictionary(static name => name, static _ => (ConfigurationValue)new BooleanValue(true), StringComparer.Ordinal);

        var registry = new DynamicKeyRegistry();
        foreach (var source in new[] { defaults, custom, environmentKeys, file })
        {
            registry.Register(source);
        }

        foreach (var dynamicKey in registry.Keys)
        {
            defaults.TryAdd(dynamicKey, new BooleanValue(true));
        }

        var userValues = UserValues(defaults.Keys, file, environment, custom);
        var warnings = IgnoredWarnings(userValues.Keys).ToList();
        PropertyAliases.ApplyAliases(userValues);
        PropertyAliases.ApplyDirectives(userValues);
        warnings.AddRange(PropertyAliases.DeprecationWarnings(userValues));

        return new MergeResult(WithDefaults(defaults, userValues), defaults.Keys.ToFrozenSet(StringComparer.Ordinal), [.. warnings]);
    }

    private static Dictionary<string, ConfigurationValue> UserValues(
        IEnumerable<string> properties,
        Dictionary<string, ConfigurationValue> file,
        EnvironmentOverrides environment,
        Dictionary<string, ConfigurationValue> custom)
    {
        var userValues = new Dictionary<string, ConfigurationValue>(StringComparer.Ordinal);
        foreach (var property in properties)
        {
            var value = custom.GetValueOrDefault(property)
                ?? (environment.Find(property) is { } fromEnvironment ? new StringValue(fromEnvironment) : null)
                ?? file.GetValueOrDefault(property);
            if (value is not null)
            {
                userValues[property] = value;
            }
        }

        return userValues;
    }

    private static ConfigurationTable WithDefaults(Dictionary<string, ConfigurationValue> defaults, Dictionary<string, ConfigurationValue> userValues)
    {
        var table = new ConfigurationTable();
        foreach (var (property, defaultValue) in defaults)
        {
            table[property] = userValues.GetValueOrDefault(property) ?? (defaultValue is StringValue { Value: DefaultConfiguration.Unset } ? new StringValue(string.Empty) : defaultValue);
        }

        return table;
    }

    private static IEnumerable<string> IgnoredWarnings(IEnumerable<string> providedProperties) =>
        providedProperties
            .Order(StringComparer.Ordinal)
            .Select(IgnoredProperties.WarningFor)
            .OfType<string>();
}
