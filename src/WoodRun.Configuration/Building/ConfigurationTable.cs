using System.Collections.Immutable;

namespace WoodRun.Configuration.Building;

internal sealed class ConfigurationTable
{
    private readonly Dictionary<string, ConfigurationValue> _values = new(StringComparer.Ordinal);

    public IEnumerable<string> Keys => _values.Keys;

    public IReadOnlyDictionary<string, ConfigurationValue> Values => _values;

    public ConfigurationValue? this[string key]
    {
        get => _values.GetValueOrDefault(key);
        set
        {
            if (value is null)
            {
                _values.Remove(key);
            }
            else
            {
                _values[key] = value;
            }
        }
    }

    public bool Contains(string key) => _values.ContainsKey(key);

    public string? GetString(string key) => this[key] is StringValue text ? text.Value : null;

    public double? GetNumber(string key) => this[key] is NumberValue number ? number.Value : null;

    public bool GetBoolean(string key) => this[key] is BooleanValue { Value: true };

    public ImmutableArray<string> GetList(string key) => this[key] is ListValue list ? list.Items : [];

    public void SetList(string key, IEnumerable<string> items) => this[key] = new ListValue([.. items]);

    public void SetString(string key, string? value) => this[key] = value is null ? null : new StringValue(value);
}
