using System.Collections.Frozen;

namespace WoodRun.Llm.Drivers;

public sealed class LlmDriverRegistry
{
    private readonly FrozenDictionary<string, ILlmDriver> _drivers;

    public LlmDriverRegistry(IEnumerable<ILlmDriver> drivers)
    {
        ArgumentNullException.ThrowIfNull(drivers);
        _drivers = drivers.ToFrozenDictionary(static driver => driver.Provider, StringComparer.Ordinal);
    }

    public IEnumerable<string> Providers => _drivers.Keys;

    public ILlmDriver? Find(string provider) => _drivers.GetValueOrDefault(provider);

    public static string MissingDriver(string provider) =>
        string.Concat("could not instantiate woodrun.llm.drivers.", provider, " package");
}
