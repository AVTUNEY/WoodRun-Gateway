using System.Text.Json.Nodes;
using WoodRun.Core.Tools;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Entities.Services;

internal static class ServiceUrlShorthand
{
    private const string DefaultProtocol = "http";
    private const string SecureProtocol = "https";
    private const double DefaultPort = 80;
    private const double SecurePort = 443;

    public static ShorthandField Field { get; } = new()
    {
        Field = new FieldDefinition { Name = "url", Type = FieldType.String },
        Expand = Expand,
    };

    private static JsonObject? Expand(JsonNode? value)
    {
        var text = LuaValues.TryGetString(value, out var url) ? url : LuaFormat.NodeText(value);
        var parsed = SocketUrl.Parse(text);
        if (parsed is null)
        {
            return null;
        }

        var port = parsed.Port is null ? null : LuaNumber.Parse(parsed.Port);
        var protocol = parsed.Scheme ?? ProtocolForPort(port) ?? DefaultProtocol;
        return new JsonObject
        {
            ["protocol"] = protocol,
            ["host"] = parsed.Host,
            ["port"] = PortValue(port, parsed.Port, protocol),
            ["path"] = parsed.Path,
        };
    }

    private static string? ProtocolForPort(double? port) => port switch
    {
        DefaultPort => DefaultProtocol,
        SecurePort => SecureProtocol,
        _ => null,
    };

    private static JsonValue PortValue(double? port, string? portText, string protocol)
    {
        if (port is { } number)
        {
            return JsonValue.Create(number);
        }

        if (portText is not null)
        {
            return JsonValue.Create(portText);
        }

        return JsonValue.Create(protocol == SecureProtocol ? SecurePort : DefaultPort);
    }
}
