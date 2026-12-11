using System.Text.Json.Serialization;

namespace WoodRun.Llm.Schemas;

public sealed record LlmModelOptions
{
    public int? MaxTokens { get; init; }

    public double? InputCost { get; init; }

    public double? OutputCost { get; init; }

    public double? Temperature { get; init; }

    public double? TopP { get; init; }

    public int? TopK { get; init; }

    public string? AnthropicVersion { get; init; }

    public string? AzureInstance { get; init; }

    public string? AzureApiVersion { get; init; }

    public string? AzureDeploymentId { get; init; }

    [JsonPropertyName("llama2_format")]
    public string? Llama2Format { get; init; }

    public string? MistralFormat { get; init; }

    public string? UpstreamUrl { get; init; }

    public string? UpstreamPath { get; init; }

    public LlmGeminiOptions? Gemini { get; init; }

    public LlmBedrockOptions? Bedrock { get; init; }

    public LlmHuggingfaceOptions? Huggingface { get; init; }
}
