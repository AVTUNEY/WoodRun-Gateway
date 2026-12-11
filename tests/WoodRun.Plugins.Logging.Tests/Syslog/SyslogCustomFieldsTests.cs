using WoodRun.Plugins.Logging.Syslog;
using WoodRun.Plugins.Logging.Tests.Support;

namespace WoodRun.Plugins.Logging.Tests.Syslog;

public sealed class SyslogCustomFieldsTests
{
    private const string Config = """{"log_level":"warning","successful_severity":"warning","client_errors_severity":"warning","server_errors_severity":"warning"}""";

    private static readonly SyslogDefinition _definition = new();

    [Fact(DisplayName = "Plugin: syslog (log) logs custom values is refused (D42)")]
    public void Custom_values_are_refused() =>
        LuaCustomFields.AssertRejected(_definition, Config, """{"new_field":"return 123","route":"return nil"}""");
}
