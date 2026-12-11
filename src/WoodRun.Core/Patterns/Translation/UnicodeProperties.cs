namespace WoodRun.Core.Patterns.Translation;

internal static class UnicodeProperties
{
    private static readonly string[] _categories =
    [
        "L", "Lu", "Ll", "Lt", "Lm", "Lo", "M", "Mn", "Mc", "Me", "N", "Nd", "Nl", "No",
        "P", "Pc", "Pd", "Ps", "Pe", "Pi", "Pf", "Po", "S", "Sm", "Sc", "Sk", "So",
        "Z", "Zs", "Zl", "Zp", "C", "Cc", "Cf", "Cs", "Co", "Cn",
    ];

    private static readonly Dictionary<string, string[]> _byLooseName = BuildTable();

    public static string[] ClassItems(string name, bool negated, bool isPcre)
    {
        var loose = Loose(name);
        var known = isPcre ? IsPcreName(loose) : loose != "l&";
        var categories = (known ? _byLooseName.GetValueOrDefault(loose) : null)
            ?? throw new UnsupportedRegexConstructException(
                $"Unicode property '{name}' is not supported (only general categories are; scripts and binary properties are rejected)");
        if (negated && categories.Length > 1)
        {
            throw new UnsupportedRegexConstructException($"negated multi-category property '{name}' is not supported");
        }
        var prefix = negated ? "\\P{" : "\\p{";
        return [.. categories.Select(category => category == "Any" ? "\\s\\S" : prefix + category + "}")];
    }

    private static bool IsPcreName(string loose) =>
        loose is "l&" or "lc" or "any" || _categories.Contains(loose, StringComparer.OrdinalIgnoreCase);

    private static string Loose(string name)
    {
        var trimmed = name;
        foreach (var prefix in new[] { "gc=", "generalcategory=", "general_category=" })
        {
            if (trimmed.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                trimmed = trimmed[prefix.Length..];
            }
        }
        return new string([.. trimmed.Where(static c => c is not (' ' or '_' or '-')).Select(char.ToLowerInvariant)]);
    }

    private static Dictionary<string, string[]> BuildTable()
    {
        var table = _categories.ToDictionary(static c => c.ToLowerInvariant(), static c => new[] { c }, StringComparer.Ordinal);
        string[] cased = ["Lu", "Ll", "Lt"];
        table["l&"] = cased;
        table["lc"] = cased;
        table["casedletter"] = cased;
        table["any"] = ["Any"];
        foreach (var (longName, category) in LongNames())
        {
            table[longName] = [category];
        }
        return table;
    }

    private static IEnumerable<(string LongName, string Category)> LongNames() =>
    [
        ("letter", "L"), ("uppercaseletter", "Lu"), ("lowercaseletter", "Ll"), ("titlecaseletter", "Lt"),
        ("modifierletter", "Lm"), ("otherletter", "Lo"), ("mark", "M"), ("combiningmark", "M"),
        ("nonspacingmark", "Mn"), ("spacingmark", "Mc"), ("enclosingmark", "Me"), ("number", "N"),
        ("decimalnumber", "Nd"), ("digit", "Nd"), ("letternumber", "Nl"), ("othernumber", "No"),
        ("punctuation", "P"), ("connectorpunctuation", "Pc"), ("dashpunctuation", "Pd"),
        ("openpunctuation", "Ps"), ("closepunctuation", "Pe"), ("initialpunctuation", "Pi"),
        ("finalpunctuation", "Pf"), ("otherpunctuation", "Po"), ("symbol", "S"), ("mathsymbol", "Sm"),
        ("currencysymbol", "Sc"), ("modifiersymbol", "Sk"), ("othersymbol", "So"), ("separator", "Z"),
        ("spaceseparator", "Zs"), ("lineseparator", "Zl"), ("paragraphseparator", "Zp"), ("other", "C"),
        ("control", "Cc"), ("format", "Cf"), ("surrogate", "Cs"), ("privateuse", "Co"), ("unassigned", "Cn"),
    ];
}
