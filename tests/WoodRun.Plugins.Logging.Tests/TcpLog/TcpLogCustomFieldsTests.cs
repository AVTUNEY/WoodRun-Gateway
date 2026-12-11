using WoodRun.Plugins.Logging.TcpLog;
using WoodRun.Plugins.Logging.Tests.Support;

namespace WoodRun.Plugins.Logging.Tests.TcpLog;

public sealed class TcpLogCustomFieldsTests
{
    private const string Config = """{"host":"127.0.0.1","port":35001}""";

    private static readonly TcpLogDefinition _definition = new();

    [Fact(DisplayName = "Plugin: tcp-log custom log values by lua: logs custom values is refused (D42)")]
    public void Custom_values_are_refused() => LuaCustomFields.AssertRejected(_definition, Config, LuaCustomFields.NewValues);

    [Fact(DisplayName = "Plugin: tcp-log custom log values by lua: unsets existing log values is refused (D42)")]
    public void Unsetting_values_is_refused() => LuaCustomFields.AssertRejected(_definition, Config, LuaCustomFields.UnsetRoute);
}
