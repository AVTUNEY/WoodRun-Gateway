using System.Text.Json;

namespace WoodRun.Core.Snapshots;

public sealed record UntypedEntity(JsonElement Json);
