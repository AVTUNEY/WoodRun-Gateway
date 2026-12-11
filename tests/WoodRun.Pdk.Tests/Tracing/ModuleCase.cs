using WoodRun.Pdk.Tracing;

namespace WoodRun.Pdk.Tests.Tracing;

public sealed record ModuleCase(
    string Description,
    IReadOnlyDictionary<string, string> Request,
    PropagationSettings Settings,
    Func<TraceContext, TraceContext> Callback,
    IReadOnlyDictionary<string, string> Expected)
{
    public override string ToString() => Description;
}
