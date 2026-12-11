namespace WoodRun.Core.Protobuf;

public sealed record ProtoEncodeResult(byte[]? Bytes, string? Error)
{
    public bool IsEncoded => Bytes is not null;
}
