namespace WoodRun.Plugins.Transform.GrpcWeb;

internal readonly record struct GrpcWebEncoding(bool IsKnown, bool IsBase64Text, bool HasGrpcFraming, bool IsProtoMessage)
{
    public static GrpcWebEncoding Unknown => default;
}
