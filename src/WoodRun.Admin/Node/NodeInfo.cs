using System.Text.Json.Nodes;

namespace WoodRun.Admin.Node;

public sealed record NodeInfo
{
    public const string ProductName = "woodrun";

    public required string NodeId { get; init; }

    public required string Hostname { get; init; }

    public required string Version { get; init; }

    public JsonObject Configuration { get; init; } = [];

    public IReadOnlyList<string> AllowedOrigins { get; init; } = [];

    public string LogLevel { get; init; } = "notice";

    public IReadOnlyDictionary<string, int> AvailablePlugins { get; init; } = new Dictionary<string, int>();

    public string ServerToken => ProductName + "/" + Version;

    public string Role { get; init; } = "traditional";
}
