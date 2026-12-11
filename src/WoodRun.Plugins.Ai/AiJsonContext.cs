using System.Text.Json.Serialization;
using WoodRun.Plugins.Ai.AiPromptDecorator;
using WoodRun.Plugins.Ai.AiPromptGuard;
using WoodRun.Plugins.Ai.AiPromptTemplate;
using WoodRun.Plugins.Ai.AiProxy;
using WoodRun.Plugins.Ai.AiRequestTransformer;
using WoodRun.Plugins.Ai.AiResponseTransformer;

namespace WoodRun.Plugins.Ai;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
[JsonSerializable(typeof(AiProxyConfig))]
[JsonSerializable(typeof(AiPromptDecoratorConfig))]
[JsonSerializable(typeof(AiPromptGuardConfig))]
[JsonSerializable(typeof(AiPromptTemplateConfig))]
[JsonSerializable(typeof(AiRequestTransformerConfig))]
[JsonSerializable(typeof(AiResponseTransformerConfig))]
internal sealed partial class AiJsonContext : JsonSerializerContext;
