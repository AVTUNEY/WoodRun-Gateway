namespace WoodRun.Core.Protobuf;

internal sealed class ProtoService(string name)
{
    public string Name { get; } = name;

    public List<ProtoServiceMethod> Methods { get; } = [];
}
