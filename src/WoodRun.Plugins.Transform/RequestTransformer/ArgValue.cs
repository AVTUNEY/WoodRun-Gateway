namespace WoodRun.Plugins.Transform.RequestTransformer;

internal sealed record ArgValue(string? Value, IReadOnlyList<ArgValue>? Items)
{
    public static ArgValue Flag { get; } = new(null, null);

    public bool IsList => Items is not null;

    public static ArgValue Text(string value) => new(value, null);

    public ArgValue AsList() => new(null, [this]);

    public ArgValue Append(ArgValue value) => new(null, [.. Items ?? [this], value]);

    public string Encode(string name)
    {
        if (Items is { } items)
        {
            return string.Join('&', items.Select(item => item.Encode(name)).Where(static part => part.Length > 0));
        }

        return Value is null ? ArgTable.Escape(name) : ArgTable.Escape(name) + "=" + ArgTable.Escape(Value);
    }
}
