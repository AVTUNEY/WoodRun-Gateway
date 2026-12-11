using System.Collections.Frozen;

namespace WoodRun.Core.Protobuf;

internal static class ProtoScalarTypes
{
    private static readonly FrozenDictionary<string, ProtoValueKind> _byName = new Dictionary<string, ProtoValueKind>(StringComparer.Ordinal)
    {
        ["double"] = ProtoValueKind.Double,
        ["float"] = ProtoValueKind.Float,
        ["int64"] = ProtoValueKind.Int64,
        ["uint64"] = ProtoValueKind.UInt64,
        ["int32"] = ProtoValueKind.Int32,
        ["fixed64"] = ProtoValueKind.Fixed64,
        ["fixed32"] = ProtoValueKind.Fixed32,
        ["bool"] = ProtoValueKind.Bool,
        ["string"] = ProtoValueKind.String,
        ["bytes"] = ProtoValueKind.Bytes,
        ["uint32"] = ProtoValueKind.UInt32,
        ["sfixed32"] = ProtoValueKind.SFixed32,
        ["sfixed64"] = ProtoValueKind.SFixed64,
        ["sint32"] = ProtoValueKind.SInt32,
        ["sint64"] = ProtoValueKind.SInt64,
    }.ToFrozenDictionary(StringComparer.Ordinal);

    public static bool TryGet(string name, out ProtoValueKind kind) => _byName.TryGetValue(name, out kind);

    public static bool IsPackable(ProtoValueKind kind) => kind is not (ProtoValueKind.String or ProtoValueKind.Bytes or ProtoValueKind.Message or ProtoValueKind.Unresolved);

    public static bool IsIntegral(ProtoValueKind kind) => kind is ProtoValueKind.Int32 or ProtoValueKind.Int64 or ProtoValueKind.UInt32 or ProtoValueKind.UInt64
        or ProtoValueKind.SInt32 or ProtoValueKind.SInt64 or ProtoValueKind.Fixed32 or ProtoValueKind.Fixed64 or ProtoValueKind.SFixed32 or ProtoValueKind.SFixed64;
}
