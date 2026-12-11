namespace WoodRun.Core.Patterns.Translation;

internal static class RustCaseOrbits
{
    private static readonly string[] _orbits =
    [
        "kKK", "sSſ", "σςΣ", "μΜµ", "βΒϐ",
        "θΘϑϴ", "φΦϕ", "πΠϖ", "κΚϰ",
        "ρΡϱ", "εΕϵ", "ιΙͅι", "åÅÅ",
        "ωΩΩ", "ßẞ",
    ];

    private static readonly Dictionary<int, string> _byMember = Build();

    public static string? Find(int codePoint) => _byMember.GetValueOrDefault(codePoint);

    private static Dictionary<int, string> Build()
    {
        var table = new Dictionary<int, string>();
        foreach (var orbit in _orbits)
        {
            foreach (var member in orbit)
            {
                table[member] = orbit;
            }
        }
        return table;
    }
}
