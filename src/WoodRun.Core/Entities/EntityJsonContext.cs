using System.Text.Json.Serialization;

namespace WoodRun.Core.Entities;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
[JsonSerializable(typeof(Service))]
[JsonSerializable(typeof(Route))]
[JsonSerializable(typeof(Upstream))]
[JsonSerializable(typeof(Target))]
[JsonSerializable(typeof(Consumer))]
[JsonSerializable(typeof(Certificate))]
[JsonSerializable(typeof(Sni))]
[JsonSerializable(typeof(CaCertificate))]
[JsonSerializable(typeof(PluginInstance))]
[JsonSerializable(typeof(Key))]
[JsonSerializable(typeof(KeySet))]
[JsonSerializable(typeof(Vault))]
[JsonSerializable(typeof(Workspace))]
[JsonSerializable(typeof(Parameter))]
[JsonSerializable(typeof(Tag))]
internal sealed partial class EntityJsonContext : JsonSerializerContext;
