using WoodRun.Llm.Drivers.Anthropic;
using WoodRun.Llm.Drivers.Azure;
using WoodRun.Llm.Drivers.Bedrock;
using WoodRun.Llm.Drivers.Cohere;
using WoodRun.Llm.Drivers.Gemini;
using WoodRun.Llm.Drivers.Huggingface;
using WoodRun.Llm.Drivers.Llama2;
using WoodRun.Llm.Drivers.Mistral;
using WoodRun.Llm.Drivers.OpenAi;

namespace WoodRun.Llm.Drivers;

public static class LlmDrivers
{
    public static LlmDriverRegistry Create(LlmDriverServices services) => new(
    [
        new OpenAiDriver(services),
        new AnthropicDriver(services),
        new CohereDriver(services),
        new AzureDriver(services),
        new MistralDriver(services),
        new Llama2Driver(services),
        new HuggingfaceDriver(services),
        new GeminiDriver(services),
        new BedrockDriver(services),
    ]);
}
