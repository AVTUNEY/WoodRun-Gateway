using WoodRun.Core.Entities;
using WoodRun.Pdk.Streams;

namespace WoodRun.Proxy.Streams;

internal static class StreamHashValues
{
    public static string Compute(StreamContext context, Upstream upstream) =>
        Identifier(context, upstream.HashOn) ?? (upstream.HashOn is null or HashInput.None ? "" : Identifier(context, upstream.HashFallback) ?? "");

    private static string? Identifier(StreamContext context, HashInput? input) => input switch
    {
        HashInput.Ip => context.ClientIp?.ToString(),
        HashInput.Consumer => context.Consumer?.Id ?? context.Credential?.Id,
        _ => null,
    };
}
