namespace WoodRun.Pdk.Tracing;

internal interface ITraceExtractor
{
    IReadOnlyList<string> Headers { get; }

    TraceContext? Read(TraceHeaders headers);
}
