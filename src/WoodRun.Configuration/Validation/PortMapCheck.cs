using WoodRun.Configuration.Parsing;

namespace WoodRun.Configuration.Validation;

internal sealed class PortMapCheck : IConfigurationCheck
{
    public const string Property = "port_maps";

    private const int MinimumPort = 1;
    private const int MaximumPort = 65535;
    private const char Separator = ':';

    public void Check(ValidationContext context)
    {
        foreach (var portMap in context.Values.GetList(Property))
        {
            if (ParseMapping(portMap) is null)
            {
                context.AddError("invalid port mapping (`port_maps`): " + portMap);
            }
        }
    }

    public static (int HostPort, int GatewayPort)? ParseMapping(string portMap)
    {
        var separator = portMap.IndexOf(Separator, StringComparison.Ordinal);
        if (separator < 0)
        {
            return null;
        }

        var hostPort = ParsePort(portMap[..separator]);
        var gatewayPort = ParsePort(portMap[(separator + 1)..]);
        return hostPort is { } host && gatewayPort is { } gateway ? (host, gateway) : null;
    }

    private static int? ParsePort(string text) =>
        LuaNumber.TryParse(text, out var port) && LuaNumber.IsInteger(port) && port is >= MinimumPort and <= MaximumPort
            ? (int)port
            : null;
}
