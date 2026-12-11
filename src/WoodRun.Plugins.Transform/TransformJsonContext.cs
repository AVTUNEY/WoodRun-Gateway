using System.Text.Json.Serialization;
using WoodRun.Plugins.Transform.CorrelationId;
using WoodRun.Plugins.Transform.GrpcGateway;
using WoodRun.Plugins.Transform.GrpcWeb;
using WoodRun.Plugins.Transform.StandardWebhooks;

namespace WoodRun.Plugins.Transform;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
[JsonSerializable(typeof(CorrelationIdConfig))]
[JsonSerializable(typeof(GrpcGatewayConfig))]
[JsonSerializable(typeof(GrpcWebConfig))]
[JsonSerializable(typeof(RequestTransformer.RequestTransformerConfig))]
[JsonSerializable(typeof(ResponseTransformer.ResponseTransformerConfig))]
[JsonSerializable(typeof(StandardWebhooksConfig))]
internal sealed partial class TransformJsonContext : JsonSerializerContext;
