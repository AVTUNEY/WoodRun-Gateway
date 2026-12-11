using WoodRun.Pdk.Context;

namespace WoodRun.Llm.Requests;

public sealed class PluginRequestValues(PluginContext context) : ILlmRequestValues
{
    public string? GetHeader(string name) => context.Request.GetHeader(name);

    public string? GetUriCapture(string name) =>
        context.UriCaptures is { } captures && captures.TryGetValue(name, out var value) ? value : null;

    public string? GetQueryArgument(string name)
    {
        var value = context.Request.GetQueryArgument(name);
        return value.IsMissing ? null : value.Values[0];
    }
}
