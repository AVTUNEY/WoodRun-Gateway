namespace WoodRun.Pdk.Context;

public sealed record PluginExit(int Status, string? Body, IReadOnlyList<KeyValuePair<string, string>> Headers, PluginExitKind Kind)
{
    public byte[]? RawBody { get; init; }
}
