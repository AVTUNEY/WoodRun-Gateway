namespace WoodRun.Cli;

public sealed class CliArguments
{
    private static readonly Dictionary<string, string> _aliases = new(StringComparer.Ordinal)
    {
        ["-c"] = "conf",
        ["--conf"] = "conf",
        ["-p"] = "prefix",
        ["--prefix"] = "prefix",
        ["-a"] = "all",
        ["--all"] = "all",
        ["-y"] = "yes",
        ["--yes"] = "yes",
        ["-q"] = "quiet",
        ["--quiet"] = "quiet",
        ["-f"] = "force",
        ["--force"] = "force",
        ["--db-timeout"] = "db_timeout",
        ["--lock-timeout"] = "lock_timeout",
    };

    private static readonly HashSet<string> _flags = new(StringComparer.Ordinal) { "all", "yes", "quiet", "force" };

    private readonly Dictionary<string, string> _options = new(StringComparer.Ordinal);

    public IReadOnlyList<string> Positionals { get; private init; } = [];

    public string? Option(string name) => _options.GetValueOrDefault(name);

    public bool Flag(string name) => _options.ContainsKey(name);

    public string? Positional(int index) => index < Positionals.Count ? Positionals[index] : null;

    public static CliArguments? Parse(IReadOnlyList<string> args)
    {
        var positionals = new List<string>();
        var parsed = new CliArguments { Positionals = positionals };
        for (var index = 0; index < args.Count; index++)
        {
            var token = args[index];
            if (!token.StartsWith('-'))
            {
                positionals.Add(token);
                continue;
            }

            if (!_aliases.TryGetValue(token, out var name))
            {
                return null;
            }

            if (_flags.Contains(name))
            {
                parsed._options[name] = "true";
                continue;
            }

            if (++index >= args.Count)
            {
                return null;
            }

            parsed._options[name] = args[index];
        }

        return parsed;
    }
}
