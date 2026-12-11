using System.Runtime;

internal static class StartupHook
{
    public static void Initialize()
    {
        var values = GC.GetConfigurationVariables();
        var datas = values["GCDynamicAdaptationMode"];
        Console.WriteLine($"load-gc server={GCSettings.IsServerGC} datas={datas} processors={Environment.ProcessorCount}");
    }
}
