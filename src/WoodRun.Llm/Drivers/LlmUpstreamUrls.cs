using System.Collections.Frozen;
using WoodRun.Llm.Schemas;

namespace WoodRun.Llm.Drivers;

public static class LlmUpstreamUrls
{
    public const string GeminiVertex = "gemini_vertex";
    public const string PostMethod = "POST";

    private static readonly FrozenDictionary<string, string> _formats = new Dictionary<string, string>
    {
        [LlmProviders.OpenAi] = "https://api.openai.com:443",
        [LlmProviders.Anthropic] = "https://api.anthropic.com:443",
        [LlmProviders.Cohere] = "https://api.cohere.com:443",
        [LlmProviders.Azure] = "https://{0}.openai.azure.com:443/openai/deployments/{1}",
        [LlmProviders.Gemini] = "https://generativelanguage.googleapis.com",
        [GeminiVertex] = "https://{0}",
        [LlmProviders.Bedrock] = "https://bedrock-runtime.{0}.amazonaws.com",
        [LlmProviders.Mistral] = "https://api.mistral.ai:443",
        [LlmProviders.Huggingface] = "https://api-inference.huggingface.co/models/{0}",
    }.ToFrozenDictionary(StringComparer.Ordinal);

    private static readonly FrozenDictionary<string, LlmOperation> _operations = new Dictionary<string, LlmOperation>
    {
        [Key(LlmProviders.OpenAi, LlmRouteTypes.Completions)] = new("/v1/completions", PostMethod),
        [Key(LlmProviders.OpenAi, LlmRouteTypes.Chat)] = new("/v1/chat/completions", PostMethod),
        [Key(LlmProviders.Anthropic, LlmRouteTypes.Completions)] = new("/v1/complete", PostMethod),
        [Key(LlmProviders.Anthropic, LlmRouteTypes.Chat)] = new("/v1/messages", PostMethod),
        [Key(LlmProviders.Cohere, LlmRouteTypes.Completions)] = new("/v1/generate", PostMethod),
        [Key(LlmProviders.Cohere, LlmRouteTypes.Chat)] = new("/v1/chat", PostMethod),
        [Key(LlmProviders.Azure, LlmRouteTypes.Completions)] = new("/completions", PostMethod),
        [Key(LlmProviders.Azure, LlmRouteTypes.Chat)] = new("/chat/completions", PostMethod),
        [Key(LlmProviders.Gemini, LlmRouteTypes.Chat)] = new("/v1beta/models/{0}:{1}", PostMethod),
        [Key(GeminiVertex, LlmRouteTypes.Chat)] = new("/v1/projects/{0}/locations/{1}/publishers/google/models/{2}:{3}", null),
        [Key(LlmProviders.Mistral, LlmRouteTypes.Chat)] = new("v1/chat/completions", PostMethod),
        [Key(LlmProviders.Huggingface, LlmRouteTypes.Completions)] = new("/models/{0}", PostMethod),
        [Key(LlmProviders.Huggingface, LlmRouteTypes.Chat)] = new("/models/{0}", PostMethod),
        [Key(LlmProviders.Bedrock, LlmRouteTypes.Chat)] = new("/model/{0}/{1}", PostMethod),
    }.ToFrozenDictionary(StringComparer.Ordinal);

    public static string? Format(string provider) => _formats.GetValueOrDefault(provider);

    public static LlmOperation? Operation(string provider, string routeType) => _operations.GetValueOrDefault(Key(provider, routeType));

    private static string Key(string provider, string routeType) => string.Concat(provider, " ", routeType);
}
