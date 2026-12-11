namespace WoodRun.Core.Protobuf;

internal sealed class ProtoMessage(string fullName, bool isProto3)
{
    private readonly Dictionary<string, ProtoField> _byName = new(StringComparer.Ordinal);
    private readonly Dictionary<int, ProtoField> _byNumber = [];

    public string FullName { get; } = fullName;

    public bool IsProto3 { get; } = isProto3;

    public bool IsMapEntry { get; init; }

    public List<ProtoField> Fields { get; } = [];

    public void Add(ProtoField field)
    {
        Fields.Add(field);
        _byName[field.Name] = field;
        _byNumber.TryAdd(field.Number, field);
    }

    public ProtoField? FieldNamed(string name) => _byName.GetValueOrDefault(name);

    public ProtoField? FieldNumbered(int number) => _byNumber.GetValueOrDefault(number);
}
