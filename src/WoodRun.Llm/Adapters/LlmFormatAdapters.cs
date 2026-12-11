using WoodRun.Llm.Adapters.Bedrock;
using WoodRun.Llm.Adapters.Gemini;

namespace WoodRun.Llm.Adapters;

public static class LlmFormatAdapters
{
    public static LlmFormatAdapterRegistry Create() => new(
    [
        new BedrockFormatAdapter(),
        new GeminiFormatAdapter(),
    ]);
}
