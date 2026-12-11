using System.Text.Json;

namespace WoodRun.Core.Snapshots;

public sealed record EntityRow<T>(string Id, T Entity, JsonElement Json)
    where T : class;
