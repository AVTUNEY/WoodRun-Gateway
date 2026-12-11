using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Traffic.ProxyCache;

public readonly record struct ProxyCacheAdminResult(int Status, JsonObject? Body = null);
