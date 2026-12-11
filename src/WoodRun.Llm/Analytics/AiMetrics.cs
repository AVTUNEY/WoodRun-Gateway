namespace WoodRun.Llm.Analytics;

public sealed class AiMetrics(TimeProvider time)
{
    private const int MetricCount = 6;
    private const double MillisecondsPerSecond = 1000;

    private readonly double?[] _values = new double?[MetricCount];
    private long? _requestStart;

    public double? Set(AiMetric metric, double? value)
    {
        _values[(int)metric] = value;
        return value;
    }

    public double Add(AiMetric metric, double increment)
    {
        var value = (_values[(int)metric] ?? 0) + increment;
        _values[(int)metric] = value;
        return value;
    }

    public double Get(AiMetric metric)
    {
        if (_values[(int)metric] is { } value)
        {
            return value;
        }

        return metric switch
        {
            AiMetric.TimePerOutputTokenLatency => Get(AiMetric.CompletionTokens) is var completion and > 0
                ? Get(AiMetric.EndToEndLatency) / completion
                : 0,
            AiMetric.TotalTokens => Get(AiMetric.PromptTokens) + Get(AiMetric.CompletionTokens),
            _ => 0,
        };
    }

    public void RecordRequestStart() => _requestStart ??= time.GetTimestamp();

    public double RecordRequestEnd()
    {
        if (_requestStart is not { } start)
        {
            return 0;
        }

        var latency = time.GetElapsedTime(start).TotalSeconds;
        Set(AiMetric.EndToEndLatency, Math.Floor(latency * MillisecondsPerSecond));
        return latency;
    }
}
