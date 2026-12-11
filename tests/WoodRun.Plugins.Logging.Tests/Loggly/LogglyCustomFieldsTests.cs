using WoodRun.Plugins.Logging.Loggly;
using WoodRun.Plugins.Logging.Tests.Support;

namespace WoodRun.Plugins.Logging.Tests.Loggly;

public sealed class LogglyCustomFieldsTests
{
    private const string Config = """{"host":"127.0.0.1","port":20000,"key":"123456789"}""";

    private static readonly LogglyDefinition _definition = new();

    [Fact(DisplayName = "Plugin: loggly custom log values by lua: logs custom values is refused (D42)")]
    public void Custom_values_are_refused() => LuaCustomFields.AssertRejected(_definition, Config, LuaCustomFields.NewValues);

    [Fact(DisplayName = "Plugin: loggly custom log values by lua: unsets existing log values is refused (D42)")]
    public void Unsetting_values_is_refused() => LuaCustomFields.AssertRejected(_definition, Config, LuaCustomFields.UnsetRoute);
}
