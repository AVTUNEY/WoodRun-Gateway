using System.Collections.Frozen;

namespace WoodRun.Pdk.Tracing.Instrumentation;

public sealed class TraceOptions : IDisposable
{
    private readonly PluginActivityObserver? _observer;
    internal AsyncLocal<TraceInvocation?>? Current { get; }

    private readonly FrozenSet<string> _instruments;
    private readonly FrozenDictionary<(string Phase, string Plugin), string> _pluginNames;

    private TraceOptions(IEnumerable<string> instruments, double rate, IEnumerable<string> plugins)
    {
        _instruments = instruments.ToFrozenSet(StringComparer.Ordinal);
        Rate = rate;
        if (Enabled("http_client") || Enabled("db_query"))
        {
            Current = new();
            _observer = new PluginActivityObserver(this, Current);
        }

        var names = new Dictionary<(string, string), string>();
        foreach (var phase in new[] { "rewrite", "access", "header_filter" })
        {
            if (Enabled("plugin_" + phase))
            {
                foreach (var name in plugins)
                {
                    names[(phase, name)] = $"woodrun.{phase}.plugin.{name}";
                }
            }
        }

        _pluginNames = names.ToFrozenDictionary();
    }

    public void Dispose() => _observer?.Dispose();

    public double Rate { get; }

    public static TraceOptions? Create(IReadOnlyCollection<string> instruments, double rate, IEnumerable<string> plugins) =>
        instruments.Count == 0 || instruments.Contains("off") ? null : new(instruments, rate, plugins);

    public bool Enabled(string name) => _instruments.Contains("all") || _instruments.Contains(name);

    internal string? PluginName(string phase, string name) => _pluginNames.GetValueOrDefault((phase, name));
}
