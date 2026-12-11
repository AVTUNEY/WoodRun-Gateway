using WoodRun.Llm.Schemas;

namespace WoodRun.Llm.Analytics;

public static class LlmCost
{
    private const double TokensPerUnit = 1_000_000;

    public static double Compute(double promptTokens, double completionTokens, LlmModelOptions? options) =>
        options is { InputCost: { } input, OutputCost: { } output }
            ? ((promptTokens * input) + (completionTokens * output)) / TokensPerUnit
            : 0;

    public static void Record(AiMetrics metrics, LlmModelOptions? options)
    {
        ArgumentNullException.ThrowIfNull(metrics);
        metrics.Set(AiMetric.UsageCost, Compute(metrics.Get(AiMetric.PromptTokens), metrics.Get(AiMetric.CompletionTokens), options));
    }
}
