namespace WoodRun.Pdk.Requests;

public readonly record struct QueryValue(IReadOnlyList<string?> Values)
{
    public static QueryValue Missing { get; } = new([]);

    public bool IsMissing => Values.Count == 0;

    public bool IsMultiple => Values.Count > 1;

    public string? Text => Values.Count == 1 ? Values[0] : null;
}
