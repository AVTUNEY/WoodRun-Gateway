using WoodRun.Core.Patterns;
namespace WoodRun.Core.Patterns.Translation;

internal sealed class TranslationState(
    string pattern,
    RegexDialect dialect,
    FlagState initialFlags,
    IReadOnlyDictionary<string, int>? knownNames,
    int knownCaptureCount)
{
    public PatternReader Reader { get; } = new(pattern);

    public RegexOutput Output { get; } = new();

    public bool IsPcre => dialect == RegexDialect.Pcre;

    public FlagState Flags { get; set; } = initialFlags;

    public Stack<GroupFrame> Frames { get; } = new();

    public int CaptureCount { get; set; }

    public int KnownCaptureCount => knownCaptureCount;

    public Dictionary<string, int> Names { get; } = new(StringComparer.Ordinal);

    public int LastAtomStart { get; private set; } = -1;

    public AtomKind LastAtomKind { get; private set; } = AtomKind.None;

    public void EmitAtom(string text, AtomKind kind = AtomKind.Atom)
    {
        var start = Output.Length;
        Output.Append(text);
        MarkAtom(start, kind);
    }

    public void EmitLiteral(int codePoint)
    {
        if (IsPcre && Flags.IgnoreCase && codePoint <= sbyte.MaxValue && char.IsAsciiLetter((char)codePoint))
        {
            var letter = (char)codePoint;
            EmitAtom($"[{char.ToLowerInvariant(letter)}{char.ToUpperInvariant(letter)}]");
            return;
        }
        var orbit = !IsPcre && Flags.IgnoreCase ? RustCaseOrbits.Find(codePoint) : null;
        if (orbit is not null)
        {
            EmitAtom("[" + orbit + "]");
            return;
        }
        var start = Output.Length;
        Output.AppendLiteral(codePoint);
        MarkAtom(start, AtomKind.Atom);
    }

    public void MarkAtom(int start, AtomKind kind)
    {
        LastAtomStart = start;
        LastAtomKind = kind;
    }

    public void MarkQuantified() => LastAtomKind = AtomKind.Quantified;

    public void ResetAtom() => MarkAtom(-1, AtomKind.None);

    public int ResolveName(string name)
    {
        if (knownNames is null)
        {
            return 1;
        }
        return knownNames.TryGetValue(name, out var number)
            ? number
            : throw new UnsupportedRegexConstructException($"reference to non-existent subpattern '{name}'");
    }

    public static UnsupportedRegexConstructException Unsupported(string message) => new(message);
}
