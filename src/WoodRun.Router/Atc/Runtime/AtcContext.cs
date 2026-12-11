namespace WoodRun.Router.Atc.Runtime;

public sealed class AtcContext
{
    private readonly Dictionary<string, List<AtcValue>> _values = new(StringComparer.Ordinal);

    public void Add(string field, AtcValue value)
    {
        if (!_values.TryGetValue(field, out var values))
        {
            values = [];
            _values[field] = values;
        }

        values.Add(value);
    }

    public IReadOnlyList<AtcValue>? ValuesOf(string field) => _values.GetValueOrDefault(field);

    public void Reset() => _values.Clear();
}
