namespace WoodRun.Core.Protobuf;

internal enum ProtoValueKind
{
    Double,
    Float,
    Int64,
    UInt64,
    Int32,
    Fixed64,
    Fixed32,
    Bool,
    String,
    Bytes,
    UInt32,
    SFixed32,
    SFixed64,
    SInt32,
    SInt64,
    Message,
    Enum,
    Unresolved,
}
