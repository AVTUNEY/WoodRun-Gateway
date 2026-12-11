using System.Globalization;

namespace WoodRun.Plugins.Observability.Datadog;

internal sealed record DatadogAgent(string? Host, int? Port)
{
    public const string HostVariable = "WOODRUN_DATADOG_AGENT_HOST";
    public const string PortVariable = "WOODRUN_DATADOG_AGENT_PORT";

    public static DatadogAgent FromEnvironment()
    {
        var port = Environment.GetEnvironmentVariable(PortVariable);
        return new DatadogAgent(
            Environment.GetEnvironmentVariable(HostVariable),
            int.TryParse(port?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number : null);
    }
}
