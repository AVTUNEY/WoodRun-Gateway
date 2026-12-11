namespace WoodRun.Core.Protobuf;

public sealed record ProtoLoadResult(ProtoSchema? Schema, string? Error)
{
    public bool IsLoaded => Schema is not null;
}
