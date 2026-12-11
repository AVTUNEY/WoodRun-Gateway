namespace WoodRun.Core.Patterns.Translation;

internal static class AsciiClasses
{
    private const int ClassUniverseEnd = char.MaxValue;

    public static readonly CodeRange[] Digit = [new('0', '9')];
    public static readonly CodeRange[] Word = [new('0', '9'), new('A', 'Z'), new('_', '_'), new('a', 'z')];
    public static readonly CodeRange[] Space = [new('\t', '\r'), new(' ', ' ')];
    public static readonly CodeRange[] PcreHorizontalSpace = [new('\t', '\t'), new(' ', ' '), new(0xA0, 0xA0)];
    public static readonly CodeRange[] PcreVerticalSpace = [new('\n', '\r'), new(0x85, 0x85)];

    private static readonly Dictionary<string, CodeRange[]> _posix = new(StringComparer.Ordinal)
    {
        ["alnum"] = [new('0', '9'), new('A', 'Z'), new('a', 'z')],
        ["alpha"] = [new('A', 'Z'), new('a', 'z')],
        ["ascii"] = [new(0, 0x7F)],
        ["blank"] = [new('\t', '\t'), new(' ', ' ')],
        ["cntrl"] = [new(0, 0x1F), new(0x7F, 0x7F)],
        ["digit"] = Digit,
        ["graph"] = [new('!', '~')],
        ["lower"] = [new('a', 'z')],
        ["print"] = [new(' ', '~')],
        ["punct"] = [new('!', '/'), new(':', '@'), new('[', '`'), new('{', '~')],
        ["space"] = Space,
        ["upper"] = [new('A', 'Z')],
        ["word"] = Word,
        ["xdigit"] = [new('0', '9'), new('A', 'F'), new('a', 'f')],
    };

    public static CodeRange[]? Posix(string name) => _posix.GetValueOrDefault(name);

    public static List<CodeRange> Complement(IEnumerable<CodeRange> ranges)
    {
        var result = new List<CodeRange>();
        var next = 0;
        foreach (var range in ranges.OrderBy(static range => range.Low))
        {
            if (range.Low > next)
            {
                result.Add(new CodeRange(next, range.Low - 1));
            }
            next = Math.Max(next, range.High + 1);
        }
        if (next <= ClassUniverseEnd)
        {
            result.Add(new CodeRange(next, ClassUniverseEnd));
        }
        return result;
    }
}
