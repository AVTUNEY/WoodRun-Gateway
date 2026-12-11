namespace WoodRun.Llm.Schemas;

public static class LlmProviders
{
    public const string OpenAi = "openai";
    public const string Azure = "azure";
    public const string Anthropic = "anthropic";
    public const string Cohere = "cohere";
    public const string Mistral = "mistral";
    public const string Llama2 = "llama2";
    public const string Gemini = "gemini";
    public const string Bedrock = "bedrock";
    public const string Huggingface = "huggingface";
    public const string Unspecified = "UNSPECIFIED";

    public static IReadOnlyList<string> All { get; } = [OpenAi, Azure, Anthropic, Cohere, Mistral, Llama2, Gemini, Bedrock, Huggingface];
}
