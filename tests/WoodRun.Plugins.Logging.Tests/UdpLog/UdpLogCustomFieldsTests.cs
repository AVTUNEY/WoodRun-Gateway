using WoodRun.Plugins.Logging.Tests.Support;
using WoodRun.Plugins.Logging.UdpLog;

namespace WoodRun.Plugins.Logging.Tests.UdpLog;

public sealed class UdpLogCustomFieldsTests
{
    private const string Config = """{"host":"127.0.0.1","port":35001}""";

    private static readonly UdpLogDefinition _definition = new();

    [Fact(DisplayName = "Plugin: udp-log custom log values by lua: logs custom values is refused (D42)")]
    public void Custom_values_are_refused() => LuaCustomFields.AssertRejected(_definition, Config, LuaCustomFields.NewValues);

    [Fact(DisplayName = "Plugin: udp-log custom log values by lua: unsets existing log values is refused (D42)")]
    public void Unsetting_values_is_refused() => LuaCustomFields.AssertRejected(_definition, Config, LuaCustomFields.UnsetRoute);
}
