using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Traffic.Acme;

public readonly record struct AcmeAdminResult(int Status, JsonObject? Body = null)
{
    internal static AcmeAdminResult Message(int status, string message) => new(status, new JsonObject { ["message"] = message });
}
