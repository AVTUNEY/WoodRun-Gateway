using System.Text.Json.Nodes;

namespace WoodRun.Clustering;

public sealed record ConfigUpdate(JsonObject Config, string Hash, IReadOnlyDictionary<string, string> Hashes);
