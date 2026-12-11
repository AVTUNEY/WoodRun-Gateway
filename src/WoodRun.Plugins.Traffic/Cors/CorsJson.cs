using System.Text.Json.Serialization;

namespace WoodRun.Plugins.Traffic.Cors;

[JsonSerializable(typeof(IReadOnlyList<string>))]
internal sealed partial class CorsJson : JsonSerializerContext;
