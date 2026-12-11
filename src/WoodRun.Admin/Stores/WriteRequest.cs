using System.Text.Json.Nodes;

namespace WoodRun.Admin.Stores;

internal sealed record WriteRequest(JsonObject Values, double? Ttl);
