using System.Globalization;

namespace WoodRun.Schema.Errors;

public readonly record struct ErrorKey
{
    private ErrorKey(string? name, int index)
    {
        Name = name;
        Index = index;
    }

    public string? Name { get; }

    public int Index { get; }

    public bool IsIndex => Name is null;

    public static ErrorKey Of(string name) => new(name, 0);

    public static ErrorKey At(int index) => new(null, index);

    public static implicit operator ErrorKey(string name) => Of(name);

    public static implicit operator ErrorKey(int index) => At(index);

    public override string ToString() => Name ?? Index.ToString(CultureInfo.InvariantCulture);
}
