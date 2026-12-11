namespace WoodRun.Pdk.Requests;

public readonly record struct QueryArgument(string Name, string? Value)
{
    public bool IsFlag => Value is null;
}
