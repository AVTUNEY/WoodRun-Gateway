namespace WoodRun.Core.Protobuf;

internal sealed class ProtoEnum(string fullName)
{
    private readonly Dictionary<string, int> _byName = new(StringComparer.Ordinal);
    private readonly Dictionary<int, string> _byNumber = [];

    public string FullName { get; } = fullName;

    public void Add(string name, int number)
    {
        _byName[name] = number;
        _byNumber.TryAdd(number, name);
    }

    public bool TryGetNumber(string name, out int number) => _byName.TryGetValue(name, out number);

    public string? NameOf(int number) => _byNumber.GetValueOrDefault(number);
}
