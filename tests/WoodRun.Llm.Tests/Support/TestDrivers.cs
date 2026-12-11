using Microsoft.Extensions.Logging.Abstractions;
using WoodRun.Llm.Client;
using WoodRun.Llm.Drivers;
using WoodRun.Llm.Drivers.Bedrock;
using WoodRun.Llm.Drivers.Gemini;
using WoodRun.Llm.Drivers.OpenAi;
using WoodRun.Pdk.Aws;

namespace WoodRun.Llm.Tests.Support;

internal static class TestDrivers
{
    public static LlmDriverServices Services { get; } = new(new LlmHttp(), TimeProvider.System, NullLoggerFactory.Instance);

    public static OpenAiDriver OpenAi { get; } = new(Services);

    public static GeminiDriver Gemini { get; } = new(Services, static _ => null);

    public static BedrockDriver Bedrock { get; } = new(Services, new AwsEnvironment(static _ => null, static _ => null));
}
