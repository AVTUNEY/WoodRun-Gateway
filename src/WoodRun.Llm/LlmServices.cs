using Microsoft.Extensions.Logging;
using WoodRun.Llm.Adapters;
using WoodRun.Llm.Client;
using WoodRun.Llm.Drivers;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Llm;

public sealed class LlmServices
{
    private const string LoggerCategory = "WoodRun.Llm";

    public LlmServices(PluginServices services, Func<LlmDriverServices, LlmDriverRegistry>? drivers = null, LlmFormatAdapterRegistry? adapters = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        Time = services.TimeProvider;
        Logger = services.LoggerFactory.CreateLogger(LoggerCategory);
        Http = new LlmHttp();
        Drivers = (drivers ?? LlmDrivers.Create)(new LlmDriverServices(Http, Time, services.LoggerFactory));
        Adapters = adapters ?? LlmFormatAdapters.Create();
    }

    public TimeProvider Time { get; }

    public ILogger Logger { get; }

    public LlmHttp Http { get; }

    public LlmDriverRegistry Drivers { get; }

    public LlmFormatAdapterRegistry Adapters { get; }
}
