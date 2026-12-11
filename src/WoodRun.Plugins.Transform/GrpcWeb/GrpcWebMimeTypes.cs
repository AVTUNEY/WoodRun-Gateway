using System.Collections.Frozen;

namespace WoodRun.Plugins.Transform.GrpcWeb;

internal static class GrpcWebMimeTypes
{
    private static readonly FrozenDictionary<string, GrpcWebEncoding> _encodings = new Dictionary<string, GrpcWebEncoding>(StringComparer.Ordinal)
    {
        ["application/grpc-web"] = new(true, false, true, true),
        ["application/grpc-web-text"] = new(true, true, true, true),
        ["application/grpc-web+proto"] = new(true, false, true, true),
        ["application/grpc-web-text+proto"] = new(true, true, true, true),
        ["application/grpc-web+json"] = new(true, false, true, false),
        ["application/grpc-web-text+json"] = new(true, true, true, false),
        ["application/json"] = new(true, false, false, false),
    }.ToFrozenDictionary(StringComparer.Ordinal);

    public static GrpcWebEncoding For(string? mimeType) =>
        mimeType is not null && _encodings.TryGetValue(mimeType, out var encoding) ? encoding : GrpcWebEncoding.Unknown;
}
