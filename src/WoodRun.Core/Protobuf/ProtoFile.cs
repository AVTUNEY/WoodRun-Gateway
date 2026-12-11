namespace WoodRun.Core.Protobuf;

internal sealed class ProtoFile(string name)
{
    public string Name { get; } = name;

    public string? Package { get; set; }

    public string Syntax { get; set; } = "proto2";

    public bool IsProto3 => Syntax == "proto3";

    public List<ProtoImport> Imports { get; } = [];

    public List<ProtoMessage> Messages { get; } = [];

    public List<ProtoEnum> Enums { get; } = [];

    public List<ProtoService> Services { get; } = [];

    public List<ProtoTypeScope> Scopes { get; } = [];
}
