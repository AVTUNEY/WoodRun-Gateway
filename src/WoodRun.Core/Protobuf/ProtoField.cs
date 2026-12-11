namespace WoodRun.Core.Protobuf;

internal sealed class ProtoField(string name, int number, ProtoLabel label, string typeName)
{
    public string Name { get; } = name;

    public int Number { get; } = number;

    public ProtoLabel Label { get; } = label;

    public string TypeName { get; set; } = typeName;

    public ProtoValueKind Kind { get; set; } = ProtoScalarTypes.TryGet(typeName, out var kind) ? kind : ProtoValueKind.Unresolved;

    public string? OneofName { get; init; }

    public bool? Packed { get; set; }

    public ProtoMessage? Message { get; set; }

    public ProtoEnum? Enum { get; set; }

    public bool IsRepeated => Label == ProtoLabel.Repeated;

    public bool IsMap => Message is { IsMapEntry: true } && IsRepeated;
}
