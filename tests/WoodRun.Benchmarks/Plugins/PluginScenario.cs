namespace WoodRun.Benchmarks.Plugins;

internal sealed record PluginScenario(
    string Plugins,
    IReadOnlyList<KeyValuePair<string, string>> Headers,
    string? ServiceUrl = null,
    string Path = "/",
    byte[]? Body = null,
    string? ContentType = null,
    string Instrumentations = "off");
