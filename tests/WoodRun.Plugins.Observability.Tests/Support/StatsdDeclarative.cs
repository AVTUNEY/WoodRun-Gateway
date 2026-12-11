using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Observability.Tests.Support;

internal static class StatsdDeclarative
{
    public const string ApiKey = "metrics-key";
    public const string KeyAuth = """{"name":"key-auth"}""";
    public const string ConsumerId = "8a1f5e2c-6b7d-4c3e-9f0a-1b2c3d4e5f60";
    public const string WorkspaceId = WoodRun.Declarative.Loading.DeclarativeConfigLoader.DefaultWorkspaceId;

    public static string RouteId(int index) => $"6c0b7e2a-0000-4000-8000-{index:D12}";

    public static string ServiceId(int index) => $"5b1a6d39-0000-4000-8000-{index:D12}";

    public static string Plugin(string name, string config, int port, string? protocols = null)
    {
        var settings = JsonNode.Parse(config)!.AsObject();
        settings.TryAdd("host", "127.0.0.1");
        settings.TryAdd("port", port);
        var protocolList = protocols is null ? "" : $$""" "protocols":{{protocols}}, """;
        return $$"""{"name":"{{name}}",{{protocolList}}"config":{{settings.ToJsonString()}}}""";
    }

    public static string Route(string id, string host, params string[] plugins) =>
        $$"""{"id":"{{id}}","hosts":["{{host}}"],"plugins":[{{string.Join(',', plugins)}}]}""";

    public static string Service(string id, string? name, string url, params string[] routes)
    {
        var naming = name is null ? "" : $$""" "name":"{{name}}", """;
        return $$"""{"id":"{{id}}",{{naming}}"url":"{{url}}","routes":[{{string.Join(',', routes)}}]}""";
    }

    public static string Config(string username, string customId, IEnumerable<string> services, string routes = "", string plugins = "") => $$"""
        {"_format_version":"3.0",
         "consumers":[{"id":"{{ConsumerId}}","username":"{{username}}","custom_id":"{{customId}}","keyauth_credentials":[{"key":"{{ApiKey}}"}]}],
         "services":[{{string.Join(',', services)}}],
         "routes":[{{routes}}],
         "plugins":[{{plugins}}]}
        """;
}
