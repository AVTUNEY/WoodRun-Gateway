using System.Text;

namespace WoodRun.Core.Patterns.Translation;

internal sealed class CharClassBuilder
{
    private const int AsciiCaseOffset = 'a' - 'A';
    private readonly List<CodeRange> _ranges = [];
    private readonly List<string> _items = [];

    public bool Negated { get; set; }

    public bool IsEmpty => _ranges.Count == 0 && _items.Count == 0;

    public bool HasAstral => _ranges.Any(static range => range.High > char.MaxValue);

    public void AddRange(int low, int high) => _ranges.Add(new CodeRange(low, high));

    public void AddRanges(IEnumerable<CodeRange> ranges) => _ranges.AddRange(ranges);

    public void AddItem(string netClassItem) => _items.Add(netClassItem);

    public void AddItems(IEnumerable<string> netClassItems) => _items.AddRange(netClassItems);

    public void UnionWith(CharClassBuilder other)
    {
        if (other.Negated)
        {
            throw new UnsupportedRegexConstructException("negated nested character classes are not supported");
        }
        _ranges.AddRange(other._ranges);
        _items.AddRange(other._items);
    }

    public void FoldAsciiCase()
    {
        var folded = new List<CodeRange>();
        foreach (var range in _ranges)
        {
            AddShifted(folded, range, 'A', 'Z', AsciiCaseOffset);
            AddShifted(folded, range, 'a', 'z', -AsciiCaseOffset);
        }
        _ranges.AddRange(folded);
    }

    public string ToPattern()
    {
        if (IsEmpty)
        {
            return Negated ? "[\\s\\S]" : "(?!)";
        }
        var builder = new StringBuilder("[");
        if (Negated)
        {
            builder.Append('^');
        }
        foreach (var range in _ranges)
        {
            AppendRange(builder, range);
        }
        foreach (var item in _items)
        {
            builder.Append(item);
        }
        return builder.Append(']').ToString();
    }

    private static void AddShifted(List<CodeRange> target, CodeRange range, int low, int high, int offset)
    {
        var start = Math.Max(range.Low, low);
        var end = Math.Min(range.High, high);
        if (start <= end)
        {
            target.Add(new CodeRange(start + offset, end + offset));
        }
    }

    private static void AppendRange(StringBuilder builder, CodeRange range)
    {
        builder.Append(RegexOutput.ClassLiteral(range.Low));
        if (range.High != range.Low)
        {
            builder.Append('-').Append(RegexOutput.ClassLiteral(range.High));
        }
    }
}
